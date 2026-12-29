using System.Globalization;
using System.Text;
using UnityEngine;

public static class CardLocalizationKeys
{
    // Every info panel title is localized independently of the card artwork.
    public static bool ShouldLocalizeInfoTitle(GameObject card)
    {
        return card != null;
    }

    public static bool ShouldLocalizeTitle(GameObject card)
    {
        if (card == null || card.CompareTag("Mercado") || card.CompareTag("Sobre") ||
            card.GetComponent<ComprarSobre>() != null || GetStationId(card) != null)
            return false;
        string id = Normalize(GetCardId(card));
        return id != "mercado" && id != "market" && !id.StartsWith("sobre ") &&
            !id.StartsWith("comprarsobres");
    }

    public static string GetCardId(GameObject card)
    {
        if (card == null)
            return string.Empty;
        return card.name.Replace("(Clone)", string.Empty).Trim();
    }

    public static string TitleKey(GameObject card)
    {
        string stationId = GetStationId(card);
        return stationId == null ? "CardTitle:" + GetCardId(card) : "StationTitle:" + stationId;
    }

    public static string DescriptionKey(GameObject card)
    {
        string stationId = GetStationId(card);
        return stationId == null ? "CardDescription:" + GetCardId(card) : "StationDescription:" + stationId;
    }

    public static string GetDisplayName(InspectableObject item)
    {
        if (item == null)
            return string.Empty;
        return string.IsNullOrWhiteSpace(item.objectName) ? GetCardId(item.gameObject) : item.objectName;
    }

    private static string GetStationId(GameObject card)
    {
        if (card == null)
            return null;

        InspectableObject item = card.GetComponent<InspectableObject>();
        string name = Normalize(item != null ? item.objectName : string.Empty);
        switch (name)
        {
            case "sobre de semillas":
            case "seeds pack":
            case "seed pack":
                return "Seeds";
            case "sobre de granja":
            case "animals pack":
            case "animal pack":
            case "farm pack":
                return "Farm";
            case "sobre de recursos":
            case "resources pack":
            case "resource pack":
                return "Resources";
            case "sobre de pesca":
            case "fishing pack":
                return "Fishing";
            default:
                return null;
        }
    }

    private static string Normalize(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;
        string decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        foreach (char character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }
        return builder.ToString().Trim().ToLowerInvariant();
    }
}
