using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.TextCore.LowLevel;

public static class CardFarmLocalizationSetup
{
    private const string LocalizationFolder = "Assets/JuegoCartas/Localization";
    private const string TranslationsPath = LocalizationFolder + "/CardFarmTranslations.tsv";
    private const string FontSourceFolder = "Assets/JuegoCartas/Fonts/Source";
    private const string FontAssetFolder = "Assets/JuegoCartas/Fonts/Runtime";
    private static readonly string[] LocaleCodes = { "en", "es", "fr", "de", "ru", "zh-Hans", "ja", "ko", "pt" };
    private static readonly Dictionary<string, string> LocaleNames = new Dictionary<string, string>
    {
        { "en", "English" }, { "es", "Español" }, { "fr", "Français" }, { "de", "Deutsch" },
        { "ru", "Русский" }, { "zh-Hans", "简体中文" }, { "ja", "日本語" }, { "ko", "한국어" }, { "pt", "Português" }
    };

    [MenuItem("CardFarm/Localization/Build Languages")]
    public static void BuildLanguages()
    {
        try
        {
            var settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(LocalizationFolder + "/Localization Settings.asset");
            if (settings == null)
                throw new InvalidOperationException("No se encontró la configuración de Localization del proyecto.");
            LocalizationEditorSettings.ActiveLocalizationSettings = settings;

            List<Locale> locales = EnsureLocales();
            List<string[]> rows = ReadTranslations();
            PopulateStringTable("UI String Table", rows.Where(row =>
                !row[0].StartsWith("CardTitle:") && !row[0].StartsWith("CardDescription:") &&
                !row[0].StartsWith("StationTitle:") && !row[0].StartsWith("StationDescription:")), locales);
            PopulateStringTable("Card Data", rows.Where(row =>
                row[0].StartsWith("CardTitle:") || row[0].StartsWith("CardDescription:") ||
                row[0].StartsWith("StationTitle:") || row[0].StartsWith("StationDescription:")), locales);

            Dictionary<string, TMP_FontAsset> fonts = CreateFontAssets();
            ConfigureGlobalFontFallbacks(fonts);
            PopulateFontTable(locales, fonts);

            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
            if (!string.IsNullOrEmpty(result.Error))
                Debug.LogError("CardFarm: la configuración de idiomas se guardó, pero falló la compilación de Addressables: " + result.Error);
            else
                Debug.Log("CardFarm: idiomas, traducciones, fuentes y contenido Addressables preparados correctamente.");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            EditorUtility.DisplayDialog("CardFarm · Localización", "No se pudo completar la configuración. Revisa la consola de Unity para ver el error.", "Aceptar");
        }
    }

    private static List<Locale> EnsureLocales()
    {
        var locales = new List<Locale>();
        foreach (string code in LocaleCodes)
        {
            Locale locale = LocalizationEditorSettings.GetLocale(code);
            if (locale == null)
            {
                locale = Locale.CreateLocale(code);
                locale.LocaleName = LocaleNames[code];
                locale.SortOrder = (ushort)(Array.IndexOf(LocaleCodes, code) * 10);
                string localePath = LocalizationFolder + "/Locale-" + code.Replace('-', '_') + ".asset";
                AssetDatabase.CreateAsset(locale, localePath);
                LocalizationEditorSettings.AddLocale(locale, false);
            }
            else
            {
                locale.LocaleName = LocaleNames[code];
                locale.SortOrder = (ushort)(Array.IndexOf(LocaleCodes, code) * 10);
                EditorUtility.SetDirty(locale);
            }
            locales.Add(locale);
        }
        return locales;
    }

    private static List<string[]> ReadTranslations()
    {
        if (!File.Exists(TranslationsPath))
            throw new FileNotFoundException("No se encontró el TSV de traducciones.", TranslationsPath);

        string[] lines = File.ReadAllLines(TranslationsPath, Encoding.UTF8);
        var rows = new List<string[]>();
        for (int line = 1; line < lines.Length; line++)
        {
            if (string.IsNullOrWhiteSpace(lines[line]))
                continue;
            string[] cells = lines[line].Split('\t');
            if (cells.Length != LocaleCodes.Length + 1)
                throw new InvalidDataException("La fila " + (line + 1) + " del TSV debe tener 10 columnas; tiene " + cells.Length + ".");
            if (cells.Any(string.IsNullOrWhiteSpace))
                throw new InvalidDataException("La fila " + (line + 1) + " del TSV contiene una traducción vacía.");
            rows.Add(cells);
        }
        return rows;
    }

    private static void PopulateStringTable(string collectionName, IEnumerable<string[]> rows, List<Locale> locales)
    {
        StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(collectionName);
        if (collection == null)
            collection = LocalizationEditorSettings.CreateStringTableCollection(collectionName, LocalizationFolder, locales);
        if (collection == null)
            throw new InvalidOperationException("No se pudo crear la colección de textos " + collectionName + ".");

        foreach (Locale locale in locales)
        {
            StringTable table = collection.GetTable(locale.Identifier) as StringTable;
            if (table == null)
                table = collection.AddNewTable(locale.Identifier) as StringTable;
            if (table == null)
                throw new InvalidOperationException("No se pudo crear la tabla " + collectionName + " para " + locale.Identifier.Code + ".");

            foreach (string[] row in rows)
            {
                string key = row[0];
                string value = row[Array.IndexOf(LocaleCodes, locale.Identifier.Code) + 1];
                StringTableEntry entry = table.GetEntry(key);
                if (entry == null)
                    entry = table.AddEntry(key, value);
                else
                    entry.Value = value;
            }
            EditorUtility.SetDirty(table);
        }
        EditorUtility.SetDirty(collection.SharedData);
        EditorUtility.SetDirty(collection);
    }

    private static Dictionary<string, TMP_FontAsset> CreateFontAssets()
    {
        Directory.CreateDirectory(FontAssetFolder);
        AssetDatabase.Refresh();
        return new Dictionary<string, TMP_FontAsset>
        {
            { "Latin", CreateFontAsset("NotoSans", "NotoSans.ttf") },
            { "Chinese", CreateFontAsset("NotoSansSC", "NotoSansSC.ttf") },
            { "Japanese", CreateFontAsset("NotoSansJP", "NotoSansJP.ttf") },
            { "Korean", CreateFontAsset("NotoSansKR", "NotoSansKR.ttf") }
        };
    }

    private static void ConfigureGlobalFontFallbacks(Dictionary<string, TMP_FontAsset> fonts)
    {
        TMP_Settings settings = TMP_Settings.instance;
        if (settings == null)
            throw new InvalidOperationException("No se encontraron los ajustes de TextMesh Pro (TMP Settings). ");

        var serializedSettings = new SerializedObject(settings);
        SerializedProperty fallbackList = serializedSettings.FindProperty("m_fallbackFontAssets");
        if (fallbackList == null)
            throw new InvalidOperationException("TextMesh Pro no expone la lista global de fuentes fallback.");

        var configuredFonts = TMP_Settings.fallbackFontAssets == null
            ? new List<TMP_FontAsset>()
            : TMP_Settings.fallbackFontAssets.Where(font => font != null && !fonts.Values.Contains(font)).ToList();
        configuredFonts.Add(fonts["Chinese"]);
        configuredFonts.Add(fonts["Japanese"]);
        configuredFonts.Add(fonts["Korean"]);
        configuredFonts.Add(fonts["Latin"]);
        configuredFonts = configuredFonts.Where(font => font != null).Distinct().ToList();

        fallbackList.arraySize = configuredFonts.Count;
        for (int i = 0; i < configuredFonts.Count; i++)
        {
            SerializedProperty element = fallbackList.GetArrayElementAtIndex(i);
            element.objectReferenceValue = configuredFonts[i];
        }
        serializedSettings.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(settings);
    }

    private static TMP_FontAsset CreateFontAsset(string assetName, string sourceFile)
    {
        string assetPath = FontAssetFolder + "/" + assetName + " SDF.asset";
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
        if (existing != null && existing.material != null && existing.atlasTextures != null && existing.atlasTextures.Length > 0)
            return existing;

        Font source = AssetDatabase.LoadAssetAtPath<Font>(FontSourceFolder + "/" + sourceFile);
        if (source == null)
            throw new FileNotFoundException("No se pudo importar la fuente " + sourceFile + " como Font de Unity.");

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(source, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        if (fontAsset == null)
            throw new InvalidOperationException("TextMesh Pro no pudo crear un Font Asset para " + sourceFile + ".");

        fontAsset.name = assetName + " SDF";
        fontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        fontAsset.isMultiAtlasTexturesEnabled = true;
        AssetDatabase.CreateAsset(fontAsset, assetPath);
        foreach (Texture2D atlas in fontAsset.atlasTextures)
        {
            if (atlas == null)
                continue;
            if (string.IsNullOrEmpty(atlas.name))
                atlas.name = assetName + " Atlas";
            if (!AssetDatabase.IsSubAsset(atlas))
                AssetDatabase.AddObjectToAsset(atlas, assetPath);
        }
        if (fontAsset.material != null)
        {
            fontAsset.material.name = assetName + " Material";
            if (fontAsset.atlasTextures.Length > 0)
                fontAsset.material.mainTexture = fontAsset.atlasTextures[0];
            if (!AssetDatabase.IsSubAsset(fontAsset.material))
                AssetDatabase.AddObjectToAsset(fontAsset.material, assetPath);
        }
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();

        UnityEngine.Object[] savedAssets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
        if (!savedAssets.Any(asset => asset is Material) || !savedAssets.Any(asset => asset is Texture2D))
            throw new InvalidOperationException("El Font Asset " + assetName + " se guardó sin su material o atlas de textura.");
        return fontAsset;
    }

    private static void PopulateFontTable(List<Locale> locales, Dictionary<string, TMP_FontAsset> fonts)
    {
        AssetTableCollection collection = LocalizationEditorSettings.GetAssetTableCollection("UI Fonts");
        if (collection == null)
            collection = LocalizationEditorSettings.CreateAssetTableCollection("UI Fonts", LocalizationFolder, locales);
        if (collection == null)
            throw new InvalidOperationException("No se pudo crear la colección de fuentes localizada.");

        foreach (Locale locale in locales)
        {
            TMP_FontAsset font;
            switch (locale.Identifier.Code)
            {
                case "zh-Hans": font = fonts["Chinese"]; break;
                case "ja": font = fonts["Japanese"]; break;
                case "ko": font = fonts["Korean"]; break;
                default: font = fonts["Latin"]; break;
            }
            collection.AddAssetToTable(locale.Identifier, "GameFont", font, false);
        }
        EditorUtility.SetDirty(collection.SharedData);
        EditorUtility.SetDirty(collection);
    }
}
