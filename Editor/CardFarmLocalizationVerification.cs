#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.SceneManagement;

// Regression check for the actual game's hierarchy-dependent fusion and sale.
public static class CardFarmLocalizationVerification
{
    private static IEnumerator run;
    private static readonly List<string> results = new List<string>();
    private static readonly List<GameObject> created = new List<GameObject>();
    private static string locale;
    private static string coins;
    private static TMP_Text coinText;
    private static DayCycleManager day;
    private static bool dayEnabled;
    private static bool paused;
    private static float timeScale;
    private static int failures;
    private static bool background;

    [MenuItem("CardFarm/Localization/Verify Mechanics and Layout %#F9")]
    public static void Verify()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogError("CardFarm verification: enter the board in Play mode first.");
            return;
        }
        if (run != null) return;
        results.Clear(); created.Clear(); failures = 0;
        locale = LanguageManager.Instance.idiomaActual;
        paused = GameManager.EstaPausado; timeScale = Time.timeScale;
        background = Application.runInBackground;
        Application.runInBackground = true;
        EditorApplication.isPaused = false;
        Time.timeScale = 0f; GameManager.PausarJuego(true);
        run = Execute(); EditorApplication.update += Step;
    }

    private static void Check(bool success, string detail)
    {
        results.Add((success ? "PASS " : "FAIL ") + detail);
        if (!success) failures++;
    }

    private static GameObject Spawn(string prefab, Vector3 position)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/JuegoCartas/Prefabs/" + prefab + ".prefab");
        if (source == null) throw new InvalidOperationException("Missing prefab " + prefab);
        GameObject card = UnityEngine.Object.Instantiate(source, position, Quaternion.identity);
        created.Add(card);
        Check(card.transform.childCount == source.transform.childCount, prefab + " preserves original direct children");
        Collider[] original = source.GetComponentsInChildren<Collider>(true);
        Check(card.GetComponentsInChildren<Collider>(true).Length == original.Length, prefab + " preserves colliders");
        return card;
    }

    private static void Drop(GameObject card)
    {
        DragAndDropController drag = card.GetComponent<DragAndDropController>();
        typeof(DragAndDropController).GetField("selectedObject", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(drag, card);
        typeof(DragAndDropController).GetMethod("TryStack", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(drag, new object[] { card });
    }

    private static void CheckOcclusion(GameObject lower, GameObject upper, bool coplanar = false)
    {
        Vector3 lowerPosition = lower.transform.position, upperPosition = upper.transform.position;
        int lowerLayer = lower.layer, upperLayer = upper.layer;
        var field = typeof(LocalizedCardTitleOverlay).GetField("overlay", BindingFlags.Instance | BindingFlags.NonPublic);
        var follow = typeof(LocalizedCardTitleOverlay).GetMethod("FollowCard", BindingFlags.Instance | BindingFlags.NonPublic);
        var materialUpdate = typeof(LocalizedCardTitleOverlay).GetMethod("ApplyDepthMaterials", BindingFlags.Instance | BindingFlags.NonPublic);
        var lowerComponent = lower.GetComponent<LocalizedCardTitleOverlay>();
        var upperComponent = upper.GetComponent<LocalizedCardTitleOverlay>();
        GameObject lowerLabel = (GameObject)field.GetValue(lowerComponent);
        GameObject upperLabel = (GameObject)field.GetValue(upperComponent);
        var mask = lowerLabel.GetComponentInChildren<UnityEngine.UI.Image>();
        Color maskColor = mask.color;
        GameObject cameraObject = new GameObject("CardFarm Occlusion Verification", typeof(Camera));
        Camera camera = cameraObject.GetComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true; camera.orthographicSize = 2f;
        camera.nearClipPlane = 0.1f; camera.farClipPlane = 1000f;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.gray;
        camera.cullingMask = (1 << 31) | (1 << Physics.IgnoreRaycastLayer);
        camera.transform.SetPositionAndRotation(new Vector3(1000f, 8f, 1000f), Quaternion.Euler(90f, 0f, 0f));
        RenderTexture render = new RenderTexture(256, 256, 24);
        Texture2D pixels = new Texture2D(256, 256, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        camera.targetTexture = render;
        try
        {
            lower.layer = upper.layer = 31;
            lower.transform.position = new Vector3(1000f, 0f, 1000f);
            upper.transform.position = coplanar ? new Vector3(1000f, 0f, 999f) : new Vector3(1000.5f, 0.35f, 1001f);
            upper.SetActive(false);
            upper.SetActive(true);
            follow.Invoke(lowerComponent, null); follow.Invoke(upperComponent, null);
            mask.color = Color.magenta;
            lowerLabel.GetComponent<Canvas>().worldCamera = camera;
            upperLabel.GetComponent<Canvas>().worldCamera = camera;
            materialUpdate.Invoke(lowerComponent, null); materialUpdate.Invoke(upperComponent, null);
            Physics.SyncTransforms();
            Func<Color32[]> capture = () =>
            {
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = render;
                pixels.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); pixels.Apply();
                return pixels.GetPixels32();
            };
            Color32[] coveredOn = capture();
            File.WriteAllBytes("Temp/CardFarmOcclusionCovered.png", pixels.EncodeToPNG());
            lowerLabel.SetActive(false);
            Color32[] coveredOff = capture();
            upper.SetActive(false); lowerLabel.SetActive(true);
            Color32[] visibleOn = capture();
            File.WriteAllBytes("Temp/CardFarmOcclusionVisible.png", pixels.EncodeToPNG());
            lowerLabel.SetActive(false);
            Color32[] visibleOff = capture();
            if (coplanar)
            {
                // In the same plane the foreground card covers the title and rule,
                // while leaving the price exposed. Compare actual rendered pixels.
                int hidden = 0, control = 0, exposed = 0;
                for (int y = 52; y < 211; y++)
                for (int x = 73; x < 198; x++)
                {
                    int i = y * 256 + x;
                    bool changed = !coveredOn[i].Equals(coveredOff[i]);
                    if (y < 145 && x < 183)
                    {
                        if (changed) hidden++;
                        if (!visibleOn[i].Equals(visibleOff[i])) control++;
                    }
                    if (y > 175 && changed) exposed++;
                }
                Check(control > 20, "illustrated title and rule are visible when uncovered (" + control + " pixels)");
                Check(hidden == 0, "no text pierces a coplanar card (" + hidden + " leaking pixels)");
                Check(exposed > 2, "visible part of lower card keeps its price (" + exposed + " pixels)");
                return;
            }
            int coveredDifferences = 0, visibleDifferences = 0, samples = 0;
            for (int x = 0; x < 9; x++) for (int z = 0; z < 5; z++)
            {
                Vector3 point = lower.transform.TransformPoint(-0.15f + x * 0.035f, 0.5f, 0.34f + z * 0.02f);
                Vector3 viewport = camera.WorldToViewportPoint(point);
                int index = Mathf.Clamp((int)(viewport.y * 256), 0, 255) * 256 + Mathf.Clamp((int)(viewport.x * 256), 0, 255);
                Func<Color32, Color32, bool> different = (a, b) => Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b) > 6;
                if (different(coveredOn[index], coveredOff[index])) coveredDifferences++;
                if (different(visibleOn[index], visibleOff[index])) visibleDifferences++;
                samples++;
            }
            Check(visibleDifferences > samples / 2, "render control: uncovered title mask is visible");
            Check(coveredDifferences == 0, "render depth: upper card hides lower title at all " + samples + " samples");
        }
        finally
        {
            mask.color = maskColor;
            lowerLabel.SetActive(true); upper.SetActive(true);
            lowerLabel.GetComponent<Canvas>().worldCamera = null;
            upperLabel.GetComponent<Canvas>().worldCamera = null;
            lower.layer = lowerLayer; upper.layer = upperLayer;
            lower.transform.position = lowerPosition; upper.transform.position = upperPosition;
            follow.Invoke(lowerComponent, null); follow.Invoke(upperComponent, null);
            RenderTexture.active = previous; camera.targetTexture = null;
            UnityEngine.Object.Destroy(cameraObject); UnityEngine.Object.Destroy(render); UnityEngine.Object.Destroy(pixels);
            Physics.SyncTransforms();
        }
    }

    private static IEnumerator VerifyQueues()
    {
        int season = day.estacionActual;
        day.estacionActual = 1;
        float scale = Time.timeScale;
        Time.timeScale = 4f;
        int[] existing = UnityEngine.Object.FindObjectsOfType<CartasJson>().Select(c => c.GetInstanceID()).ToArray();
        GameObject farm = Spawn("FarmLand", new Vector3(100f, -0.845f, 100f));
        GameObject hay = Spawn("Semilla Heno", new Vector3(100f, 0.2f, 100f));
        GameObject maize = Spawn("Semilla Maiz", new Vector3(100f, 0.4f, 100f));
        GameObject flower = Spawn("Semilla Flor", new Vector3(104f, 0.2f, 100f));
        GameObject invalid = Spawn("Engranaje", new Vector3(106f, 0.2f, 100f));
        maize.transform.SetParent(hay.transform, true);
        yield return null; Physics.SyncTransforms(); Drop(hay);
        yield return null; yield return null;
        var work = farm.GetComponent<CartasJson>();
        Check(hay.transform.parent == farm.transform && maize.transform.parent == farm.transform,
            "queue: real drop accepts a whole seed stack and flattens it onto the farm");
        Check(work.hijo == hay, "queue: first arriving seed starts first");
        double timeout = EditorApplication.timeSinceStartup + 4;
        while (work.slider.value < 0.12f && EditorApplication.timeSinceStartup < timeout) yield return null;
        float progress = work.slider.value;
        flower.transform.position = maize.transform.position + Vector3.up * 0.2f;
        Physics.SyncTransforms(); Drop(flower);
        invalid.transform.SetParent(farm.transform, true); invalid.transform.SetAsFirstSibling();
        yield return null; yield return null;
        Check(flower.transform.parent == farm.transform && work.hijo == hay && work.slider.value >= progress,
            "queue: adding another seed on a queued seed preserves current progress");
        hay.transform.SetParent(null, true); hay.transform.position += Vector3.left * 10f;
        yield return null; yield return null;
        Check(work.hijo == maize && hay != null, "queue: removing active seed cancels only that job and advances to maize");
        GameManager.PausarJuego(true);
        float pausedProgress = work.slider.value;
        timeout = EditorApplication.timeSinceStartup + 0.4;
        while (EditorApplication.timeSinceStartup < timeout) yield return null;
        Check(Mathf.Approximately(work.slider.value, pausedProgress), "queue: pause freezes production progress");
        GameManager.PausarJuego(false);
        hay.transform.SetParent(farm.transform, true);
        timeout = EditorApplication.timeSinceStartup + 20;
        while (maize != null && EditorApplication.timeSinceStartup < timeout) yield return null;
        yield return null;
        Check(maize == null && flower != null && hay != null && farm != null,
            "queue: maize completes first without consuming the soil or waiting seeds");
        while ((flower != null || hay != null) && EditorApplication.timeSinceStartup < timeout) yield return null;
        yield return null; yield return null;
        var outputs = UnityEngine.Object.FindObjectsOfType<CartasJson>().Where(c =>
            c != null && !existing.Contains(c.GetInstanceID()) && Vector3.Distance(c.transform.position, farm.transform.position) < 8f).ToArray();
        Check(farm != null && invalid != null && flower == null && hay == null &&
            outputs.Count(c => c.cartaEnum == CardEnum.Heno) == 1 &&
            outputs.Count(c => c.cartaEnum == CardEnum.Maiz) == 1 &&
            outputs.Count(c => c.cartaEnum == CardEnum.Flor) == 1,
            "queue: mixed seeds produce exactly one Heno, Maiz and Flor; incompatible card survives");
        GameObject winterSeed = Spawn("Semilla Heno", farm.transform.position + Vector3.up);
        day.estacionActual = 4; winterSeed.transform.SetParent(farm.transform, true);
        yield return null; yield return null;
        Check(work.hijo == null && winterSeed != null, "queue: hay remains queued during winter");
        day.estacionActual = 1;
        yield return null; yield return null;
        Check(work.hijo == winterSeed, "queue: queued seed starts when the season allows cultivation");
        winterSeed.transform.SetParent(null, true);
        yield return null; yield return null;
        Check(work.hijo == null && work.fusionCoroutine == null && !work.slider.gameObject.activeSelf,
            "queue: removing last seed clears progress and stops production");

        GameObject cow = Spawn("Vaca", new Vector3(120f, -0.845f, 100f));
        var machine = cow.GetComponent<MaquinaProduccion>(); machine.duration = 0.25f;
        GameObject feed1 = Spawn("Heno", cow.transform.position + Vector3.up);
        GameObject feed2 = Spawn("Heno", cow.transform.position + Vector3.up * 2);
        feed1.transform.SetParent(cow.transform, true);
        yield return null; yield return null;
        feed2.transform.SetParent(cow.transform, true);
        timeout = EditorApplication.timeSinceStartup + 8;
        while ((feed1 != null || feed2 != null) && EditorApplication.timeSinceStartup < timeout) yield return null;
        yield return null;
        Check(feed1 == null && feed2 == null && cow != null && UnityEngine.Object.FindObjectsOfType<CartasJson>().Count(c =>
            c.cartaEnum == CardEnum.Leche && Vector3.Distance(c.transform.position, cow.transform.position) < 8) == 2,
            "queue: cow processes inputs added during work exactly once each");

        GameObject maker = Spawn("Semillera", new Vector3(140f, -0.845f, 100f));
        var seedMaker = maker.GetComponent<Procesosmultiples>(); seedMaker.duration = 0.2f;
        GameObject crop1 = Spawn("Heno", maker.transform.position + Vector3.up);
        GameObject crop2 = Spawn("Maiz", maker.transform.position + Vector3.up * 2);
        crop1.transform.SetParent(maker.transform, true); crop2.transform.SetParent(maker.transform, true);
        timeout = EditorApplication.timeSinceStartup + 8;
        while ((crop1 != null || crop2 != null) && EditorApplication.timeSinceStartup < timeout) yield return null;
        yield return null;
        var seedOutputs = UnityEngine.Object.FindObjectsOfType<CartasJson>().Where(c =>
            Vector3.Distance(c.transform.position, maker.transform.position) < 8).ToArray();
        Check(crop1 == null && crop2 == null && maker != null &&
            seedOutputs.Count(c => c.cartaEnum == CardEnum.SemillaHeno) == 2 &&
            seedOutputs.Count(c => c.cartaEnum == CardEnum.SemillaMaiz) == 2 && maker.GetComponent<Collider>().enabled,
            "queue: seed maker processes mixed crops with two correct seeds per input and keeps raycast collider enabled");
        foreach (var card in UnityEngine.Object.FindObjectsOfType<CartasJson>())
            if (!existing.Contains(card.GetInstanceID())) { created.Add(card.gameObject); UnityEngine.Object.Destroy(card.gameObject); }
        day.estacionActual = season; Time.timeScale = scale;
        yield return null;
    }

    private static IEnumerator VerifyPackInfo(ObjectInfoPanel inspector, List<InspectableObject> packs)
    {
        string[] codes = { "en", "es", "fr", "de", "ru", "zh-Hans", "ja", "ko", "pt" };
        var translations = File.ReadAllLines("Assets/JuegoCartas/Localization/CardFarmTranslations.tsv")
            .Skip(1).Select(line => line.Split('\t')).ToDictionary(row => row[0]);
        inspector.ShowInfo(packs[0]);
        for (int column = 1; column <= codes.Length; column++)
        {
            string code = codes[column - 1];
            LanguageManager.Instance.SetLanguage(code);
            double deadline = EditorApplication.timeSinceStartup + 0.8;
            while (EditorApplication.timeSinceStartup < deadline) yield return null;
            IEnumerator noChecks = VerifyExitNoLabels(code);
            while (noChecks.MoveNext()) yield return null;
            string liveTitle = translations[CardLocalizationKeys.TitleKey(packs[0].gameObject)][column];
            Check(inspector.nameText.text == liveTitle, code + " open pack info title follows locale changes: " + inspector.nameText.text);
            foreach (InspectableObject pack in packs)
            {
                inspector.ShowInfo(pack);
                string expectedTitle = translations[CardLocalizationKeys.TitleKey(pack.gameObject)][column];
                string expectedDescription = translations[CardLocalizationKeys.DescriptionKey(pack.gameObject)][column];
                deadline = EditorApplication.timeSinceStartup + 0.8;
                while ((inspector.nameText.text != expectedTitle || inspector.descriptionText.text != expectedDescription) &&
                    EditorApplication.timeSinceStartup < deadline) yield return null;
                Canvas.ForceUpdateCanvases();
                inspector.nameText.ForceMeshUpdate(); inspector.descriptionText.ForceMeshUpdate();
                Check(inspector.nameText.text == expectedTitle && inspector.descriptionText.text == expectedDescription &&
                    !inspector.nameText.isTextOverflowing && !inspector.descriptionText.isTextOverflowing,
                    code + " " + pack.name + " localized info title/description fit: " + inspector.nameText.text);
                Check(pack.GetComponent<LocalizedCardTitleOverlay>() == null,
                    code + " " + pack.name + " still has no name overlay on its artwork");
            }
            inspector.ShowInfo(packs[0]);
            yield return null; yield return null;
        }
    }

    private static IEnumerator VerifyExitNoLabels(string code)
    {
        string[] codes = { "en", "es", "fr", "de", "ru", "zh-Hans", "ja", "ko", "pt" };
        string[] row = File.ReadAllLines("Assets/JuegoCartas/Localization/CardFarmTranslations.tsv")
            .First(line => line.StartsWith("No\t")).Split('\t');
        string expected = row[Array.IndexOf(codes, code) + 1];
        TMP_Text[] labels = Resources.FindObjectsOfTypeAll<TMP_Text>().Where(text =>
            text.gameObject.scene.IsValid() && text.transform.parent != null &&
            string.Equals(text.transform.parent.name, "no", StringComparison.OrdinalIgnoreCase)).ToArray();
        string scene = SceneManager.GetActiveScene().name;
        Check(labels.Length > 0, code + " " + scene + " contains the exit No button");
        foreach (TMP_Text label in labels)
        {
            Check(label.GetComponent<LocalizedTextLabel>() != null,
                code + " " + scene + " exit No is bound before opening the dialog");
            var inactiveParents = new List<GameObject>();
            for (Transform current = label.transform; current != null; current = current.parent)
                if (!current.gameObject.activeSelf) inactiveParents.Add(current.gameObject);
            for (int i = inactiveParents.Count - 1; i >= 0; i--) inactiveParents[i].SetActive(true);
            yield return null; yield return null;
            double deadline = EditorApplication.timeSinceStartup + 0.8;
            while (label.text != expected && EditorApplication.timeSinceStartup < deadline) yield return null;
            Canvas.ForceUpdateCanvases(); label.ForceMeshUpdate();
            Check(label.gameObject.activeInHierarchy && label.text == expected && !label.isTextOverflowing,
                code + " " + scene + " visible exit No is translated and fits: " + label.text);
            if (code == "fr")
            {
                ScreenCapture.CaptureScreenshot("Temp/CardFarmExitNo_" + scene + ".png");
                yield return null; yield return null;
            }
            foreach (GameObject parent in inactiveParents) parent.SetActive(false);
        }
    }

    private static IEnumerator VerifySeasons(LoadSystem loader)
    {
        string[] codes = { "en", "es", "fr", "de", "ru", "zh-Hans", "ja", "ko", "pt" };
        string[] keys = { "SeasonSpring", "SeasonSummer", "SeasonAutumn", "SeasonWinter" };
        var translations = File.ReadAllLines("Assets/JuegoCartas/Localization/CardFarmTranslations.tsv")
            .Skip(1).Select(line => line.Split('\t')).ToDictionary(row => row[0]);
        TMP_Text label = day.textoEstacion.GetComponent<TMP_Text>();
        bool hadSeason = PlayerPrefs.HasKey("Estacion"), hadIndex = PlayerPrefs.HasKey("EstacionActual");
        string savedSeason = PlayerPrefs.GetString("Estacion");
        int savedIndex = PlayerPrefs.GetInt("EstacionActual", 1);
        int originalSeason = day.estacionActual, originalSeasonDay = day.diaEstacion;
        string originalFile = loader.saveFileName;
        string fixture = "CardFarmSeasonVerification_" + Guid.NewGuid().ToString("N") + ".json";
        string path = Path.Combine(Application.persistentDataPath, fixture);
        File.WriteAllText(path, "{\"listaCartas\":[]}");
        loader.saveFileName = fixture;
        try
        {
            for (int season = 1; season <= 4; season++)
            for (int column = 1; column <= codes.Length; column++)
            {
                string code = codes[column - 1];
                LanguageManager.Instance.SetLanguage(code);
                day.estacionActual = season;
                day.RefreshSeasonLocalization();
                double deadline = EditorApplication.timeSinceStartup + 0.2;
                while (EditorApplication.timeSinceStartup < deadline) yield return null;
                // Real loader, same season index, but a name cached in another language.
                PlayerPrefs.SetInt("EstacionActual", season);
                PlayerPrefs.SetString("Estacion", translations[keys[season - 1]][code == "en" ? 2 : 1]);
                loader.Load();
                deadline = EditorApplication.timeSinceStartup + 0.2;
                while (EditorApplication.timeSinceStartup < deadline) yield return null;
                label.ForceMeshUpdate();
                string expected = translations[keys[season - 1]][column];
                Check(label.text == expected && DayCycleManager.CurrentSeasonIndex == season && !label.isTextOverflowing,
                    code + " load season " + season + " ignores the saved display language: " + label.text + " (expected " + expected + ")");
                string[] colors = { "#8EE68E", "#ffd445ff", "#ff932fff", "#4BB2D9" };
                ColorUtility.TryParseHtmlString(colors[season - 1], out Color expectedColor);
                Check(day.EstacionFill.GetComponent<UnityEngine.UI.Image>().color == expectedColor,
                    code + " loaded season " + season + " keeps its matching season color");
                if (season == 4 && (code == "fr" || code == "zh-Hans"))
                {
                    ScreenCapture.CaptureScreenshot("Temp/CardFarmWinter_" + code + ".png");
                    yield return null; yield return null;
                }
                int nextSeason = season % 4 + 1;
                typeof(DayCycleManager).GetMethod("EstacionUpdate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(day, null);
                deadline = EditorApplication.timeSinceStartup + 0.15;
                while (EditorApplication.timeSinceStartup < deadline) yield return null;
                Check(day.estacionActual == nextSeason && label.text == translations[keys[nextSeason - 1]][column],
                    code + " season advances " + season + " to " + nextSeason + " with a localized name: " + label.text);
                int nextColumn = column % codes.Length + 1;
                LanguageManager.Instance.SetLanguage(codes[nextColumn - 1]);
                deadline = EditorApplication.timeSinceStartup + 0.15;
                while (EditorApplication.timeSinceStartup < deadline) yield return null;
                Check(day.estacionActual == nextSeason && label.text == translations[keys[nextSeason - 1]][nextColumn],
                    codes[nextColumn - 1] + " changing language preserves season " + nextSeason + ": " + label.text);
            }
            // The scene text scanner must not infer a season from a stale label.
            day.estacionActual = 4; label.text = "Primavera";
            LanguageManager.Instance.SetLanguage("fr");
            double refreshDeadline = EditorApplication.timeSinceStartup + 0.3;
            while (EditorApplication.timeSinceStartup < refreshDeadline) yield return null;
            Check(label.text == translations["SeasonWinter"][3] && day.estacionActual == 4,
                "locale refresh uses the real winter state instead of the previous visible label: " + label.text);
        }
        finally
        {
            loader.saveFileName = originalFile;
            if (hadSeason) PlayerPrefs.SetString("Estacion", savedSeason); else PlayerPrefs.DeleteKey("Estacion");
            if (hadIndex) PlayerPrefs.SetInt("EstacionActual", savedIndex); else PlayerPrefs.DeleteKey("EstacionActual");
            PlayerPrefs.Save();
            day.estacionActual = originalSeason; day.diaEstacion = originalSeasonDay;
            day.RefreshSeasonLocalization();
            if (File.Exists(path)) File.Delete(path);
        }
    }

    private static IEnumerator Execute()
    {
        // Reload saved content and freeze the day before running tests. The
        // verification never calls SaveSystem or changes the saved card list.
        SceneManager.LoadScene("SampleScene");
        yield return null; yield return null; yield return null; yield return null;
        // Disposable fixtures must not unlock real achievements or require Steam.
        foreach (LogrosManager achievements in UnityEngine.Object.FindObjectsOfType<LogrosManager>(true))
            achievements.enabled = false;
        EditorApplication.isPaused = false;
        coinText = GameObject.Find("NumMonedas").GetComponent<TMP_Text>();
        coins = coinText.text;
        day = UnityEngine.Object.FindObjectOfType<DayCycleManager>();
        dayEnabled = day.enabled; day.enabled = false;
        // A brand-new game initially hides the market and stations behind the
        // tutorial. Expose them only in this disposable Play-mode verification.
        LoadSystem loader = UnityEngine.Object.FindObjectOfType<LoadSystem>();
        if (loader != null)
        {
            loader.panel_1_Tutorial.SetActive(false);
            loader.mercado.SetActive(true);
            loader.packsemillas1.SetActive(true); loader.packsemillas2.SetActive(true);
            loader.packsemillas3.SetActive(true); loader.packsemillas4.SetActive(true);
        }
        Time.timeScale = 1f; GameManager.PausarJuego(false);
        // Keep fixtures away from cards in the player's saved board.
        GameObject bottom = Spawn("Flor", new Vector3(200f, -0.845f, 200f));
        GameObject top = Spawn("Flor", new Vector3(200f, 0.2f, 200f));
        yield return null;
        var overlay = (GameObject)typeof(LocalizedCardTitleOverlay).GetField("overlay", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(bottom.GetComponent<LocalizedCardTitleOverlay>());
        Check(overlay.transform.parent == null, "title is outside the card hierarchy");
        Check(overlay.GetComponentsInChildren<Collider>(true).Length == 0 &&
            overlay.GetComponentsInChildren<UnityEngine.EventSystems.BaseRaycaster>(true).Length == 0 &&
            overlay.GetComponentsInChildren<UnityEngine.UI.Graphic>(true).All(g => !g.raycastTarget) &&
            !overlay.GetComponent<CanvasGroup>().blocksRaycasts, "overlay cannot intercept physics or UI raycasts");
        RectTransform mask = overlay.transform.GetChild(0).GetComponent<RectTransform>();
        Vector3 localTitle = bottom.transform.InverseTransformPoint(mask.position);
        bool illustrated = bottom.GetComponent<IllustratedCard>() != null;
        if (illustrated)
        {
            Check(Mathf.Abs(localTitle.z + 16.5f / 332f) < 0.01f, "illustrated title sits on the central ribbon");
            CheckOcclusion(bottom, top, true);
            // Meat now uses an illustrated face. Check it independently of the flower pair.
            GameObject meat = Spawn("Carne", new Vector3(210f, -0.845f, 200f));
            yield return null;
            var meatLabel = (GameObject)typeof(LocalizedCardTitleOverlay).GetField("overlay", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(meat.GetComponent<LocalizedCardTitleOverlay>());
            float meatTitle = meat.transform.InverseTransformPoint(meatLabel.transform.GetChild(0).position).z;
            Check(meat.GetComponent<IllustratedCard>() != null && Mathf.Abs(meatTitle + 16.5f / 332f) < 0.01f,
                "Carne uses the illustrated central ribbon");
            CheckOcclusion(meat, top, true);
            UnityEngine.Object.Destroy(meat);

            // Exercise the printed-title fallback without depending on an unconverted prefab.
            // Instantiate inactive so InspectableObject.Awake sees the legacy format.
            var fixture = new GameObject("Legacy title fixture");
            fixture.SetActive(false);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/JuegoCartas/Prefabs/Carne.prefab");
            var legacy = UnityEngine.Object.Instantiate(source, new Vector3(210f, -0.845f, 200f), Quaternion.identity, fixture.transform);
            created.Add(legacy);
            UnityEngine.Object.DestroyImmediate(legacy.GetComponent<IllustratedCard>());
            legacy.transform.SetParent(null, true);
            UnityEngine.Object.Destroy(fixture);
            yield return null;
            var oldOverlay = (GameObject)typeof(LocalizedCardTitleOverlay).GetField("overlay", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(legacy.GetComponent<LocalizedCardTitleOverlay>());
            float titleZ = legacy.transform.InverseTransformPoint(oldOverlay.transform.GetChild(0).position).z;
            Check(titleZ > 0.3f && titleZ < 0.45f, "title covers the original upper title band");
            CheckOcclusion(legacy, top);
            UnityEngine.Object.Destroy(legacy);
        }
        else Check(localTitle.z > 0.3f && localTitle.z < 0.45f, "title covers the original upper title band");
        top.SetActive(false); Physics.SyncTransforms();
        foreach (float z in new[] { 0f, 0.385f })
        {
            Vector3 face = bottom.transform.TransformPoint(0f, 0.5f, z);
            bool hit = Physics.Raycast(face + Vector3.up * 2f, Vector3.down, out RaycastHit ray, 3f);
            Check(hit && ray.collider.gameObject == bottom, "physics ray reaches card at local Z=" + z);
        }
        top.SetActive(true); Physics.SyncTransforms();
        if (!illustrated) CheckOcclusion(bottom, top);
        var faceMaterial = bottom.GetComponent<MeshRenderer>().sharedMaterial;
        Drop(top);
        Check(top.transform.parent == bottom.transform, "real TryStack ray stacks the two flowers");
        yield return null; yield return null;
        if (illustrated)
        {
            var surface = bottom.GetComponent<MeshRenderer>();
            var overrides = new MaterialPropertyBlock();
            surface.GetPropertyBlock(overrides);
            Check(surface.sharedMaterial == faceMaterial && overrides.GetTexture("_MainTex") == null,
                "fusion keeps the original illustrated material and texture");
            Check(!mask.GetComponent<UnityEngine.UI.Image>().enabled &&
                Mathf.Abs(bottom.transform.InverseTransformPoint(mask.position).z - localTitle.z) < 0.001f &&
                overlay.transform.Find("Rule").gameObject.activeSelf &&
                overlay.transform.Find("Price").gameObject.activeSelf,
                "fusion keeps the normal ribbon, rule and price in place");
        }
        Check(bottom.GetComponent<CartasJson>().fusionCoroutine != null, "real CartasJson starts fusion with localized titles");
        int[] before = UnityEngine.Object.FindObjectsOfType<InspectableObject>().Select(o => o.GetInstanceID()).ToArray();
        double deadline = EditorApplication.timeSinceStartup + 8;
        while (bottom != null && EditorApplication.timeSinceStartup < deadline) yield return null;
        GameObject result = UnityEngine.Object.FindObjectsOfType<InspectableObject>()
            .Where(o => !before.Contains(o.GetInstanceID()) && o.name.StartsWith("Ramo"))
            .Select(o => o.gameObject).FirstOrDefault();
        if (result != null) created.Add(result);
        Check(bottom == null && top == null && result != null, "flower + flower finishes as Ramo");
        if (result != null) UnityEngine.Object.Destroy(result);
        yield return null;

        Collider market = UnityEngine.Object.FindObjectsOfType<Collider>().First(c => c.CompareTag("Mercado"));
        Vector3 salePosition = market.bounds.center;
        salePosition.y = market.bounds.max.y + 0.2f;
        GameObject sale = Spawn("Semilla Heno", salePosition);
        yield return null; Physics.SyncTransforms();
        int oldCoins = int.Parse(coinText.text);
        int value = sale.GetComponent<DragAndDropController>().valorCarta;
        Drop(sale); yield return null; yield return null;
        Check(sale == null && int.Parse(coinText.text) == oldCoins + value, "real market ray sells the card and credits its price");

        IEnumerator queues = VerifyQueues();
        while (queues.MoveNext()) yield return null;

        IEnumerator seasons = VerifySeasons(loader);
        while (seasons.MoveNext()) yield return null;

        GameObject probe = Spawn("Flor", new Vector3(1000f, -0.845f, 1000f));
        yield return null;
        GameObject probeOverlay = (GameObject)typeof(LocalizedCardTitleOverlay).GetField("overlay", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(probe.GetComponent<LocalizedCardTitleOverlay>());
        TMP_Text probeTitle = probeOverlay.GetComponentInChildren<TMP_Text>();
        probeTitle.GetComponent<LocalizedTextLabel>().enabled = false;
        ObjectInfoPanel inspector = Resources.FindObjectsOfTypeAll<ObjectInfoPanel>().First(p => p.gameObject.scene.IsValid());
        inspector.ShowInfo(probe.GetComponent<InspectableObject>());
        Canvas.ForceUpdateCanvases();
        var coin = inspector.GetComponentsInChildren<UnityEngine.UI.Image>(true).First(image => image.transform.parent == inspector.transform);
        Bounds descriptionBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(inspector.transform, inspector.descriptionText.rectTransform);
        Bounds coinBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(inspector.transform, coin.rectTransform);
        Bounds valueBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(inspector.transform, inspector.levelText.rectTransform);
        Check(descriptionBounds.min.y >= Mathf.Max(coinBounds.max.y, valueBounds.max.y) + 16f,
            "description has a separate currency footer with at least 16 units of clearance");
        var packInfo = new List<InspectableObject>();
        foreach (string prefab in new[] { "Mercado", "Sobre Inicio", "Sobre Cultivos", "Sobre Animales", "Sobre Edificios", "Sobre Pesca", "Sobre recursos" })
        {
            GameObject excluded = Spawn(prefab, new Vector3(1100f, -0.845f, 1100f));
            Check(excluded.GetComponent<LocalizedCardTitleOverlay>() == null, prefab + " has no translated name overlay");
            packInfo.Add(excluded.GetComponent<InspectableObject>());
        }
        foreach (ComprarSobre station in UnityEngine.Object.FindObjectsOfType<ComprarSobre>(true))
        {
            Check(station.GetComponent<LocalizedCardTitleOverlay>() == null, station.name + " has no translated name overlay");
            packInfo.Add(station.GetComponent<InspectableObject>());
        }
        IEnumerator packChecks = VerifyPackInfo(inspector, packInfo);
        while (packChecks.MoveNext()) yield return null;
        inspector.ShowInfo(probe.GetComponent<InspectableObject>());
        string[][] rows = File.ReadAllLines("Assets/JuegoCartas/Localization/CardFarmTranslations.tsv").Skip(1)
            .Where(line => line.StartsWith("CardTitle:") || line.StartsWith("StationTitle:") ||
                line.StartsWith("CardDescription:") || line.StartsWith("StationDescription:"))
            .Select(line => line.Split('\t')).ToArray();
        int column = 0;
        foreach (string code in new[] { "en", "es", "fr", "de", "ru", "zh-Hans", "ja", "ko", "pt" })
        {
            column++;
            LanguageManager.Instance.SetLanguage(code);
            deadline = EditorApplication.timeSinceStartup + 0.8;
            while (EditorApplication.timeSinceStartup < deadline) yield return null;
            Canvas.ForceUpdateCanvases();
            var texts = Resources.FindObjectsOfTypeAll<TMP_Text>().Where(t => t.gameObject.scene.IsValid() &&
                t.gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(t.text)).ToArray();
            foreach (var text in texts) text.ForceMeshUpdate();
            string[] overflowing = texts.Where(t => t.isTextOverflowing).Select(t => t.name + "=" + t.text.Replace("\n", " ")).ToArray();
            Check(overflowing.Length == 0, code + " active text overflow: " + string.Join("; ", overflowing));
            var cardOverflow = new List<string>();
            foreach (string[] row in rows)
            {
                TMP_Text[] targets = row[0].StartsWith("CardTitle:") || row[0].StartsWith("StationTitle:")
                    ? new TMP_Text[] { probeTitle, inspector.nameText } : new TMP_Text[] { inspector.descriptionText };
                foreach (TMP_Text target in targets)
                {
                    target.font = LanguageManager.Instance.CurrentFont;
                    target.text = row[column];
                    LocalizedTextFit.Ensure(target);
                    target.ForceMeshUpdate(true, true);
                    if (target.isTextOverflowing) cardOverflow.Add(row[0] + " in " + target.name);
                }
            }
            Check(cardOverflow.Count == 0, code + " all " + rows.Length + " card titles/descriptions fit: " + string.Join("; ", cardOverflow));
        }
        SceneManager.LoadScene("MainMenu");
        yield return null; yield return null; yield return null;
        var dropdown = Resources.FindObjectsOfTypeAll<TMP_Dropdown>().First(d => d.name == "LanguageDropdown");
        Check(dropdown.options.Count == 9 && dropdown.options.Any(option => option.text == "English"), "selector contains all nine languages including English");
        foreach (string code in new[] { "en", "es", "fr", "de", "ru", "zh-Hans", "ja", "ko", "pt" })
        {
            LanguageManager.Instance.SetLanguage(code);
            deadline = EditorApplication.timeSinceStartup + 0.8;
            while (EditorApplication.timeSinceStartup < deadline) yield return null;
            if (code == "en") Check(dropdown.options[dropdown.value].text == "English", "English selection maps to the English locale");
            IEnumerator noChecks = VerifyExitNoLabels(code);
            while (noChecks.MoveNext()) yield return null;
            Canvas.ForceUpdateCanvases();
            var texts = Resources.FindObjectsOfTypeAll<TMP_Text>().Where(t => t.gameObject.scene.IsValid() &&
                t.rectTransform.rect.width > 0 && t.rectTransform.rect.height > 0).ToArray();
            foreach (var text in texts)
            {
                var label = text.GetComponent<LocalizedTextLabel>();
                var localizedEvent = text.GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>();
                if (label != null)
                {
                    string table = (string)typeof(LocalizedTextLabel).GetField("tableName", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(label);
                    string key = (string)typeof(LocalizedTextLabel).GetField("entryKey", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(label);
                    if (!string.IsNullOrEmpty(key)) text.text = LocalizationSettings.StringDatabase.GetLocalizedString(table, key);
                }
                else if (localizedEvent != null)
                    text.text = localizedEvent.StringReference.GetLocalizedString();
                LocalizedTextFit.Ensure(text);
                text.ForceMeshUpdate(true, true);
            }
            string[] overflowing = texts.Where(t => !string.IsNullOrWhiteSpace(t.text) && t.isTextOverflowing)
                .Select(t => t.name + "=" + t.text.Replace("\n", " ")).ToArray();
            Check(overflowing.Length == 0, code + " menu/settings text overflow: " + string.Join("; ", overflowing));
        }
        Finish();
    }

    private static void Step()
    {
        try { if (run != null && !run.MoveNext() && run != null) Finish(); }
        catch (Exception e) { Check(false, e.ToString()); Finish(); }
    }

    private static void Finish()
    {
        EditorApplication.update -= Step;
        run = null;
        foreach (var card in created) if (card != null) UnityEngine.Object.Destroy(card);
        if (coinText != null) coinText.text = coins;
        if (day != null) day.enabled = dayEnabled;
        Time.timeScale = timeScale; GameManager.PausarJuego(paused);
        Application.runInBackground = background;
        if (LanguageManager.Instance != null) LanguageManager.Instance.SetLanguage(locale);
        string report = string.Join("\n", results) + "\nFailures: " + failures;
        File.WriteAllText("Temp/CardFarmLocalizationVerification.txt", report);
        if (failures == 0) Debug.Log("CardFarm localization verification passed. " + report);
        else Debug.LogError("CardFarm localization verification failed. " + report);
    }
}
#endif
