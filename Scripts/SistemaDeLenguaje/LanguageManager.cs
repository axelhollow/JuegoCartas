using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine.Localization.Components;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LanguageManager : MonoBehaviour
{
    private const string PreferenceKey = "CardFarm.Locale";
    private static readonly string[] LocaleCodes = { "es", "fr", "de", "ru", "zh-Hans", "ja", "ko", "pt", "en" };
    private static readonly string[] LocaleNames = { "Español", "Français", "Deutsch", "Русский", "简体中文", "日本語", "한국어", "Português", "English" };

    public static LanguageManager Instance { get; private set; }
    public TMP_FontAsset CurrentFont { get; private set; }
    public Language CurrentLanguage { get; private set; } = Language.Espanol;
    public string idiomaActual = "es";
    public event Action OnLanguageChanged;

    private TMP_Dropdown languageDropdown;
    private int fontRequestId;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        idiomaActual = GetLocaleCode(LocalizationSettings.SelectedLocale);
        CurrentLanguage = GetLanguage(idiomaActual);
    }

    private IEnumerator Start()
    {
        yield return LocalizationSettings.InitializationOperation;
        LocalizationSettings.SelectedLocaleChanged += HandleLocaleChanged;

        string savedCode = PlayerPrefs.GetString(PreferenceKey, "es");
        ApplyLocale(savedCode, false);
        BindLanguageDropdown();
        LocalizeKnownSceneText();
        UpdateLocalizedFont(LocalizationSettings.SelectedLocale);
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        LocalizationSettings.SelectedLocaleChanged -= HandleLocaleChanged;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (languageDropdown != null)
            languageDropdown.onValueChanged.RemoveListener(HandleDropdownChanged);
    }

    public void SetLanguage(string language)
    {
        if (string.IsNullOrWhiteSpace(language))
            return;

        string value = language.Trim();
        string code = value;
        for (int i = 0; i < LocaleNames.Length; i++)
        {
            if (string.Equals(value, LocaleNames[i], StringComparison.OrdinalIgnoreCase))
            {
                code = LocaleCodes[i];
                break;
            }
        }

        if (string.Equals(value, "Ingles", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(value, "English", StringComparison.OrdinalIgnoreCase))
            code = "en";
        ApplyLocale(code, true);
    }

    public void CambiarIdioma(string codigo) => ApplyLocale(codigo, true);

    private void ApplyLocale(string code, bool save)
    {
        Locale locale = LocalizationSettings.AvailableLocales.Locales
            .FirstOrDefault(item => string.Equals(item.Identifier.Code, code, StringComparison.OrdinalIgnoreCase));
        if (locale == null)
        {
            locale = LocalizationSettings.AvailableLocales.Locales
                .FirstOrDefault(item => item.Identifier.Code == "es");
            code = locale != null ? locale.Identifier.Code : "es";
        }

        idiomaActual = code;
        CurrentLanguage = GetLanguage(code);
        if (locale != null && LocalizationSettings.SelectedLocale != locale)
            LocalizationSettings.SelectedLocale = locale;
        else
            HandleLocaleChanged(locale);

        if (save)
        {
            PlayerPrefs.SetString(PreferenceKey, code);
            PlayerPrefs.Save();
        }
        UpdateDropdownValue(code);
    }

    private void HandleLocaleChanged(Locale locale)
    {
        idiomaActual = GetLocaleCode(locale);
        CurrentLanguage = GetLanguage(idiomaActual);
        LocalizeKnownSceneText();
        OnLanguageChanged?.Invoke();
        UpdateLocalizedFont(locale);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        StartCoroutine(ApplyFontAfterSceneLoad());
        StartCoroutine(LocalizeSceneTextAfterLoad());
    }

    private IEnumerator LocalizeSceneTextAfterLoad()
    {
        yield return null;
        BindLanguageDropdown();
        LocalizeKnownSceneText();
    }

    private void LocalizeKnownSceneText()
    {
        var sourceToKey = new Dictionary<string, string>
        {
            { Normalize("Continuar"), "Continuar" },
            { Normalize("Nueva partida"), "Nueva partida" },
            { Normalize("Opciones"), "Opciones" },
            { Normalize("Creditos"), "Creditos" },
            { Normalize("Salir"), "Salir" },
            { Normalize("No"), "No" },
            { Normalize("Música"), "Música" },
            { Normalize("Efectos"), "Efectos" },
            { Normalize("Idioma"), "Language" },
            { Normalize("INFORMACIÓN BÁSICA"), "BasicInfo" },
            { Normalize("En Cardfarm deberás gestionar tu propia granja para poder pagar los impuestos TODOS LOS DIAS."), "TutorialIntro" },
            { Normalize("Impuestos"), "Taxes" },
            { Normalize("Si pierdes se pierden todos los datos de la partida, tendras que empezar de nuevo, buena suerte"), "TutorialLossWarning" },
            { Normalize("DERROTA"), "Defeat" },
            { Normalize("PAUSA"), "Pause" },
            { Normalize("OBJETIVO NO CUMPLIDO"), "Objetivo no cumplido" },
            { Normalize("Objetivo cumplido"), "Objetivo cumplido" },
            { Normalize("¡BIENVENIDO A CARDFARM!"), "Welcome" },
            { Normalize("Pantalla completa"), "FullScreen" },
            { Normalize("¿Quieres empezar una nueva partida?"), "NewGameConfirm" },
            { Normalize("Tu partida actual se borrará."), "SaveWillBeErased" }
        };

        foreach (TMP_Text text in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (text == null || !text.gameObject.scene.IsValid())
                continue;
            string source = Normalize(text.text);
            if (!sourceToKey.TryGetValue(source, out string key))
                continue;
            ApplyLocalizedText(text, key);
        }

        // This label belongs to a Toggle child and has appeared with
        // scene-specific markup/state on some Unity versions. Resolve it by
        // hierarchy as a second, explicit path so it never remains Spanish.
        TMP_Text fullScreenLabel = Resources.FindObjectsOfTypeAll<TMP_Text>()
            .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid() &&
                item.gameObject.name == "Etiqueta" && item.transform.parent != null &&
                item.transform.parent.name == "Pantalla completa check");
        if (fullScreenLabel != null)
            ApplyLocalizedText(fullScreenLabel, "FullScreen");

        // Dynamic season labels are driven by game state, never by their previous text.
        if (DayCycleManager.Instance != null)
            DayCycleManager.Instance.RefreshSeasonLocalization();
    }

    private static void ApplyLocalizedText(TMP_Text text, string key)
    {
        if (key == "BasicInfo")
        {
            // Some locales need more room than the original Spanish heading.
            // Keep this heading on one line so it cannot collide with the body
            // text beneath it (notably in German and Russian).
            RectTransform titleRect = text.rectTransform;
            titleRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 840f);
            text.enableAutoSizing = true;
            text.fontSize = text.fontSizeMax = 45f;
            text.fontSizeMin = 14f;
            text.enableWordWrapping = false;
        }

        LocalizedTextLabel localizer = text.GetComponent<LocalizedTextLabel>();
        if (localizer == null)
            localizer = text.gameObject.AddComponent<LocalizedTextLabel>();
        localizer.Configure("UI String Table", key, text.text, text);

        string translated = LocalizationSettings.StringDatabase.GetLocalizedString("UI String Table", key);
        if (!string.IsNullOrEmpty(translated))
            text.text = translated;
    }

    private static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;
        string normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (char character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }
        return Regex.Replace(builder.ToString(), @"\s+", " ").Trim().ToLowerInvariant();
    }
    private IEnumerator ApplyFontAfterSceneLoad()
    {
        yield return null;
        ApplyFontToLoadedTexts(TMP_Settings.defaultFontAsset);
        UpdateLocalizedFont(LocalizationSettings.SelectedLocale);
    }

    private void BindLanguageDropdown()
    {
        if (languageDropdown != null)
            return;

        // MainMenu supplies the styled control, even while the settings canvas is hidden.
        languageDropdown = Resources.FindObjectsOfTypeAll<TMP_Dropdown>()
            .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid() &&
                item.gameObject.name == "LanguageDropdown");
        if (languageDropdown == null)
            return;

        languageDropdown.ClearOptions();
        languageDropdown.AddOptions(LocaleNames.ToList());
        UpdateDropdownValue(idiomaActual);
        languageDropdown.onValueChanged.AddListener(HandleDropdownChanged);
    }

    private void HandleDropdownChanged(int index)
    {
        if (index >= 0 && index < LocaleCodes.Length)
            ApplyLocale(LocaleCodes[index], true);
    }

    private void UpdateDropdownValue(string code)
    {
        if (languageDropdown == null)
            return;
        int index = Array.FindIndex(LocaleCodes, item => string.Equals(item, code, StringComparison.OrdinalIgnoreCase));
        if (index >= 0 && languageDropdown.value != index)
            languageDropdown.SetValueWithoutNotify(index);
    }

    private void UpdateLocalizedFont(Locale locale)
    {
        if (locale == null)
            return;

        int requestId = ++fontRequestId;

        try
        {
            // Unity Localization releases this operation automatically on completion.
            var fontHandle = LocalizationSettings.AssetDatabase.GetLocalizedAssetAsync<TMP_FontAsset>(
                "UI Fonts", "GameFont", locale);
            fontHandle.Completed += handle =>
            {
                if (!this || requestId != fontRequestId || handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null)
                    return;
                ApplyFontToLoadedTexts(handle.Result);
            };
        }
        catch (Exception exception)
        {
            Debug.LogWarning("CardFarm: no se pudo cargar la fuente localizada. " + exception.Message);
        }
    }

    private static void ApplyFontToLoadedTexts(TMP_FontAsset font)
    {
        if (font == null)
            return;
        if (Instance != null)
            Instance.CurrentFont = font;
        foreach (TMP_Text text in Resources.FindObjectsOfTypeAll<TMP_Text>())
        {
            if (text != null && text.gameObject.scene.IsValid())
            {
                text.font = font;
                LocalizedTextFit.Ensure(text);
                text.ForceMeshUpdate();
            }
        }
    }

    private static string GetLocaleCode(Locale locale) => locale != null ? locale.Identifier.Code : "es";

    private static Language GetLanguage(string code)
    {
        switch (code)
        {
            case "en": return Language.Ingles;
            case "fr": return Language.Frances;
            case "de": return Language.Aleman;
            case "ru": return Language.Ruso;
            case "zh-Hans": return Language.Chino;
            case "ja": return Language.Japones;
            case "ko": return Language.Coreano;
            case "pt": return Language.Portugues;
            default: return Language.Espanol;
        }
    }
}
