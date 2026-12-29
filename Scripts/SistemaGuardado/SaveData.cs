using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int version, coins, day, season, seasonDay;
    public float dayElapsed;
    public int lifetimeSales;
    public List<JsonCarta> listaCartas = new List<JsonCarta>();

    public static SaveData Capture(DayCycleManager clock, int money)
    {
        var data = new SaveData {
            lifetimeSales = PackProgress.Instance ? PackProgress.Instance.Total : 0,
            version = 2, coins = money, day = clock.currentDay, dayElapsed = clock.ElapsedToday,
            season = clock.estacionActual, seasonDay = clock.diaEstacion
        };
        var cards = new List<GameObject>();
        foreach (var tag in new[] {"Draggable", "Sobre"})
            cards.AddRange(GameObject.FindGameObjectsWithTag(tag));

        // Preserve the actual queue order even when identical cards were bought in reverse order.
        cards.Sort((a,b) => a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex()));
        var ids = new Dictionary<GameObject,int>();
        for (int i=0; i<cards.Count; ++i) ids.Add(cards[i], i+1);
        int Id(GameObject go) => go && ids.TryGetValue(go, out var value) ? value : 0;
        foreach (var go in cards)
        {
            var tr = go.transform;
            var pos = tr.position;
            var row = new JsonCarta {
                prefabName = CardLocalizationKeys.GetCardId(go), posX = pos.x, posY = pos.y, posZ = pos.z,
                parent = tr.parent ? Id(CardStackQueue.Root(tr.parent).gameObject) : 0,
                sick = go.TryGetComponent(out Enfermedad health) && health.estaEnfermo
            };
            if (go.TryGetComponent(out CartasJson fusion) && fusion.hijo)
            {
                row.process = "fusion";
                row.input = Id(fusion.hijo);
                row.elapsed = fusion.Elapsed;
                row.result = CardLocalizationKeys.GetCardId(fusion.ActiveResult);
            }
            else if (go.TryGetComponent(out MaquinaProduccion machine) && machine.fabricando)
            {
                row.process = "machine";
                row.input = Id(machine.ActiveInput);
                row.elapsed = machine.elapsed;
            }
            else if (go.TryGetComponent(out Procesosmultiples maker) && maker.fabricando)
            {
                row.process = "seeds";
                row.input = Id(maker.ActiveInput);
                row.elapsed = maker.elapsed;
            }
            else if (go.TryGetComponent(out Criadero nursery) && nursery.First)
            {
                row.process = "pair";
                row.input = Id(nursery.First);
                row.mate = Id(nursery.Second);
                row.elapsed = nursery.Elapsed;
            }
            data.listaCartas.Add(row);
        }
        return data;
    }

    public void Write(string path)
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonUtility.ToJson(this, true));
        if (File.Exists(path)) File.Replace(temp, path, path + ".bak");
        else
        {
            File.Copy(temp, path + ".bak", true);
            File.Move(temp, path);
        }
        // Keep the original day counters available to the menu and older readers.
        PlayerPrefs.SetString("Monedas", coins.ToString());
        PlayerPrefs.SetString("NumDia", day.ToString());
        PlayerPrefs.SetFloat("DiaBarra", dayElapsed);
        PlayerPrefs.SetInt("EstacionActual", season);
        PlayerPrefs.SetInt("DiaEstacion", seasonDay);
        PlayerPrefs.SetInt("PrimerArranque", 1);
        PlayerPrefs.Save();
    }

    public static SaveData Read(string path, Dictionary<string,GameObject> catalog)
    {
        string json = File.ReadAllText(path);
        if (!json.Contains("\"listaCartas\"")) throw new InvalidDataException("Partida incompleta");
        var data = JsonUtility.FromJson<SaveData>(json);
        if (data == null || data.listaCartas == null || data.version > 2)
            throw new InvalidDataException("Formato de partida desconocido");
        foreach (var row in data.listaCartas)
        {
            if (row == null || string.IsNullOrEmpty(row.prefabName) || !catalog.ContainsKey(row.prefabName))
                throw new InvalidDataException("Carta ausente del catálogo " + row?.prefabName);
            if (!float.IsFinite(row.posX) || !float.IsFinite(row.posY) || !float.IsFinite(row.posZ))
                throw new InvalidDataException("Posición incorrecta");
        }
        if (data.version < 2)
        {
            int.TryParse(PlayerPrefs.GetString("NumDia","1").Replace("Día","").Trim(), out data.day);
            int.TryParse(PlayerPrefs.GetString("Monedas","0"), out data.coins);
            data.dayElapsed = PlayerPrefs.GetFloat("DiaBarra",0);
            data.season = PlayerPrefs.GetInt("EstacionActual",1);
            data.seasonDay = PlayerPrefs.GetInt("DiaEstacion",1);
            data.InferLegacyQueues();
        }
        if (!float.IsFinite(data.dayElapsed) || data.day < 1 || data.coins < 0)
            throw new InvalidDataException("Contadores de partida incorrectos");
        for (int i=0; i<data.listaCartas.Count; i++)
        {
            var row=data.listaCartas[i];
            int parent=row.parent;
            if (parent < 0 || parent > data.listaCartas.Count || parent == i+1 ||
                (parent != 0 && data.listaCartas[parent-1].parent != 0))
                throw new InvalidDataException("Pila incorrecta");
        }
        return data;
    }

    // Old files only contained world coordinates. Accept unique matches to AcomodarHijos.
    private void InferLegacyQueues()
    {
        listaCartas.Sort((a,b) => a.posY.CompareTo(b.posY));
        int[] length = new int[listaCartas.Count];
        for (int i=0; i<listaCartas.Count; i++)
        {
            var card = listaCartas[i];
            int found = -1;
            for (int j=0; j<i; j++)
            {
                var root = listaCartas[j];
                if (root.parent != 0 || Mathf.Abs(card.posX-root.posX) > .003f) continue;
                int step = length[j]+2;
                if (Mathf.Abs(card.posY-root.posY-.1f*step) > .003f ||
                    Mathf.Abs(card.posZ-root.posZ+.55f*step) > .003f) continue;
                if (found >= 0) { found = -1; break; }
                found = j;
            }
            if (found < 0) continue;
            card.parent = found+1;
            length[found]++;
        }
    }

    public void Restore(Dictionary<string,GameObject> catalog)
    {
        var table = new GameObject[listaCartas.Count+1];
        for (int i=1; i<table.Length; i++)
        {
            var row=listaCartas[i-1];
            var prefab=catalog[row.prefabName];
            table[i]=UnityEngine.Object.Instantiate(prefab, new Vector3(row.posX,row.posY,row.posZ),prefab.transform.rotation);
            if (table[i].TryGetComponent(out Enfermedad health)) health.estaEnfermo=row.sick;
        }
        for (int i=1; i<table.Length; i++)
        {
            int parent=listaCartas[i-1].parent;
            if (parent != 0) table[i].transform.SetParent(table[parent].transform,true);
        }
        for (int i=1; i<table.Length; i++)
        {
            var row=listaCartas[i-1];
            if (row.parent!=0 || row.input<=0 || row.input>=table.Length || !float.IsFinite(row.elapsed)) continue;
            var go=table[i];
            var input=table[row.input];
            if (input.transform.parent!=go.transform) continue;
            float seconds=Mathf.Max(0,row.elapsed);
            switch (row.process)
            {
                case "fusion":
                    if (go.TryGetComponent(out CartasJson fusion)) fusion.Resume(input,row.result,seconds);
                    break;
                case "machine":
                    if (!row.sick && go.TryGetComponent(out MaquinaProduccion machine)) machine.Resume(input,seconds);
                    break;
                case "seeds":
                    if (go.TryGetComponent(out Procesosmultiples maker)) maker.Resume(input,seconds);
                    break;
                case "pair":
                    if (row.mate>0 && row.mate<table.Length && go.TryGetComponent(out Criadero nursery))
                        nursery.Resume(input,table[row.mate],seconds);
                    break;
            }
        }
        Physics.SyncTransforms();
    }
}
