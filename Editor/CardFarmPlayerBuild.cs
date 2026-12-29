#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Tables;

public static class CardFarmPlayerBuild
{
    private static readonly string[] LocaleCodes = { "es", "en", "fr", "de", "ru", "zh-Hans", "ja", "ko", "pt" };

    [MenuItem("CardFarm/Build/Build Windows with Languages")]
    public static void BuildWindows()
    {
        string output = Argument("-cardFarmOutput") ?? Path.GetFullPath(Path.Combine(
            Application.dataPath, "..", "Builds", "CardFarmLocalized", "MiJuegoDeCartas.exe"));
        string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "CardFarmPlayerBuild.txt"));
        try
        {
            if (EditorApplication.isPlaying) throw new BuildFailedException("Exit Play mode before building CardFarm.");
            ValidateLocalization();
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null) throw new BuildFailedException("CardFarm Addressables settings are missing.");
            // Store this in the project so regular Build/Build And Run also include
            // current locales, tables and fonts, regardless of Editor preferences.
            settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0) throw new BuildFailedException("CardFarm has no enabled build scenes.");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("CardFarm player build failed: " + report.summary.result);
            string evidence = ValidateWindowsOutput(output);
            File.WriteAllText(reportPath, "SUCCESS\n" + output + "\n" + evidence + "\nLocales: " + string.Join(", ", LocaleCodes));
            Debug.Log("CardFarm player build succeeded with all language content. " + evidence);
        }
        catch (Exception exception)
        {
            File.WriteAllText(reportPath, "FAILED\n" + exception);
            throw;
        }
    }

    private static string Argument(string name)
    {
        string[] arguments = Environment.GetCommandLineArgs();
        for (int i = 0; i < arguments.Length - 1; i++) if (arguments[i] == name) return arguments[i + 1];
        return null;
    }

    private static void ValidateLocalization()
    {
        var locales = LocalizationEditorSettings.GetLocales();
        foreach (string code in LocaleCodes)
        {
            var locale = locales.FirstOrDefault(item => item.Identifier.Code == code);
            if (locale == null) throw new BuildFailedException("Missing CardFarm locale: " + code);
            foreach (string collectionName in new[] { "UI String Table", "Card Data" })
            {
                var collection = LocalizationEditorSettings.GetStringTableCollection(collectionName);
                var table = collection != null ? collection.GetTable(locale.Identifier) as StringTable : null;
                if (table == null) throw new BuildFailedException("Missing translation table: " + collectionName + " / " + code);
                foreach (var key in collection.SharedData.Entries)
                {
                    var entry = table.GetEntry(key.Id);
                    if (entry == null || string.IsNullOrWhiteSpace(entry.Value))
                        throw new BuildFailedException("Missing translation: " + collectionName + " / " + code + " / " + key.Key);
                }
            }
            var fonts = LocalizationEditorSettings.GetAssetTableCollection("UI Fonts");
            var fontTable = fonts != null ? fonts.GetTable(locale.Identifier) as AssetTable : null;
            if (fontTable == null || fontTable.GetEntry("GameFont") == null)
                throw new BuildFailedException("Missing localized font: " + code);
        }
    }

    public static string ValidateWindowsOutput(string executable)
    {
        string data = Path.Combine(Path.GetDirectoryName(executable), Path.GetFileNameWithoutExtension(executable) + "_Data");
        string aa = Path.Combine(data, "StreamingAssets", "aa");
        if (!File.Exists(Path.Combine(aa, "settings.json")))
            throw new BuildFailedException("CardFarm build is missing StreamingAssets/aa/settings.json. Language content was not included.");
        if (!Directory.GetFiles(aa, "catalog*", SearchOption.AllDirectories).Any())
            throw new BuildFailedException("CardFarm build is missing the Addressables catalog.");
        int bundles = Directory.GetFiles(aa, "*.bundle", SearchOption.AllDirectories).Length;
        if (bundles == 0) throw new BuildFailedException("CardFarm build has no Addressables bundles for languages/fonts.");
        return "Addressables settings + catalog + " + bundles + " bundled content files verified.";
    }
}

// Applies to normal Unity builds too: never report success for a Windows player
// which would start without the localization content.
public sealed class CardFarmLanguageContentBuildCheck : IPostprocessBuildWithReport
{
    public int callbackOrder => 10000;
    public void OnPostprocessBuild(BuildReport report)
    {
        if (report.summary.platform == BuildTarget.StandaloneWindows || report.summary.platform == BuildTarget.StandaloneWindows64)
            Debug.Log(CardFarmPlayerBuild.ValidateWindowsOutput(report.summary.outputPath));
    }
}
#endif
