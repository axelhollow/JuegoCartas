using System;
using System.Collections.Generic;
using UnityEngine;

// A sale advances the collection once, even when it contains a whole stack.
// Shop spending, the initial purse, closed packs and daily taxes are separate.
public sealed class PackProgress : MonoBehaviour
{
    public readonly struct Reward
    {
        public readonly int goal;
        public readonly string card, pack, station, wrapper;
        public Reward(int goal, string card, string station)
        {
            this.goal=goal; this.card=card; this.station=station;
            (pack,wrapper)=station switch {
                "Seeds" => ("Sobre Cultivos","SobreSemillas"),
                "Farm" => ("Sobre Animales","SobreGranja"),
                "Fishing" => ("Sobre Pesca","SobrePesca"),
                "Resources" => ("Sobre recursos","SobreRecursos"),
                _ => throw new ArgumentException(station)
            };
        }
    }

    // Only bonus drops. All normal cards and the original recipes stay available.
    public static readonly IReadOnlyList<Reward> Rewards = new Reward[] {
        new(8,"Semilla Flor","Seeds"),
        new(25,"Molino","Resources"),
        new(55,"Cocina","Farm"),
        new(95,"Horno","Resources"),
        new(150,"Panal","Farm"),
        new(225,"Semillera","Seeds"),
        new(320,"Caserio","Farm"),
        new(450,"Tesoro","Fishing"),
        new(620,"Criadero","Farm"),
        new(850,"Matadero","Resources")
    };
    const string Key="CardFarm.Collection.Sales.v1";
    public static PackProgress Instance {get; private set;}
    public int Total {get; private set;}
    public int Unlocked {get; private set;}
    public event Action<int> Sold;
    readonly Dictionary<string,GameObject> catalog=new();
    SalesMeter meter;
    bool dirty;
    float flushAt;

    public static void Install(DayCycleManager day)
    {
        var progress=day.gameObject.AddComponent<PackProgress>();
        Instance=progress;
        progress.meter=SalesMeter.Create(day,progress);
    }

    public void Restore(List<GameObject> prefabs,int saved)
    {
        catalog.Clear();
        foreach(var prefab in prefabs) if(prefab)catalog[prefab.name]=prefab;
        Total=Mathf.Max(0,Mathf.Max(saved,PlayerPrefs.GetInt(Key,0)));
        Unlocked=0;
        while(Unlocked<Rewards.Count && Rewards[Unlocked].goal<=Total) Unlocked++;
        if(Total>PlayerPrefs.GetInt(Key,0))Store(true);
        meter.ResetDisplay();
    }

    public void Credit(int value)
    {
        if(value<=0)return;
        int previous=Unlocked;
        Total=(int)Math.Min(int.MaxValue,(long)Total+value);
        while(Unlocked<Rewards.Count && Rewards[Unlocked].goal<=Total)Unlocked++;
        Store(previous!=Unlocked);
        Sold?.Invoke(value);
    }

    void Store(bool immediate)
    {
        PlayerPrefs.SetInt(Key,Total);
        if(!dirty)flushAt=Time.unscaledTime+1f;
        dirty=true;
        if(immediate)Flush();
    }
    void Flush(){if(dirty){PlayerPrefs.Save();dirty=false;}}
    void Update(){if(dirty && Time.unscaledTime>=flushAt)Flush();}
    void OnApplicationPause(bool paused){if(paused)Flush();}
    void OnDestroy(){Flush(); if(Instance==this)Instance=null;}

    // Preserve the starter pack, the original weights and at least two base draws.
    // First opening after an unlock is guaranteed. Further packs have one bonus slot.
    static string Claimed(Reward r)=>"CardFarm.Collection.Seen."+r.card;
    public bool NextGuaranteed(int index)
    {
        if(index<0 || index>=Unlocked)return false;
        for(int i=0;i<=index;i++)
            if(Rewards[i].pack==Rewards[index].pack && PlayerPrefs.GetInt(Claimed(Rewards[i]),0)==0)
                return i==index;
        return false;
    }
    public void ApplyBonus(string pack,List<GameObject> cards)
    {
        if(cards.Count!=3 || Unlocked==0)return;
        int available=0;
        for(int i=0;i<Unlocked;i++)
        {
            var r=Rewards[i];
            if(pack!=r.pack || !catalog.TryGetValue(r.card,out var prefab))continue;
            if(PlayerPrefs.GetInt(Claimed(r),0)==0)
            {
                cards[2]=prefab;
                PlayerPrefs.SetInt(Claimed(r),1);
                PlayerPrefs.Save();
                return;
            }
            available++;
        }
        if(available==0 || UnityEngine.Random.value>=.35f)return;
        int pick=UnityEngine.Random.Range(0,available);
        for(int i=0;i<Unlocked;i++)
        {
            var r=Rewards[i];
            if(pack==r.pack && catalog.TryGetValue(r.card,out var prefab) && pick--==0)
            { cards[2]=prefab;return; }
        }
    }
}