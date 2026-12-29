using System.Collections.Generic;
using UnityEngine;

// Names are the stable prefab IDs used in Card Data and save files.
// CardEnum is not unique (several fish share the same value).
public static class FusionRecipes
{
    public sealed class Recipe
    {
        public readonly int category;
        public readonly string station, input, result, key;
        public readonly int inputs, outputs;

        public Recipe(int group, string station, string input, string result, int inputs = 1, int outputs = 1)
        {
            category = group;
            this.station = station;
            this.input = input;
            this.result = result;
            this.inputs = inputs;
            this.outputs = outputs;
            key = "CardFarm.Fusion.v1." + station + "/" + input + "/" + result;
        }

        public bool Known => PlayerPrefs.GetInt(key) == 1;
    }

    public static readonly IReadOnlyList<Recipe> All = new Recipe[]
    {
        new(0, "FarmLand", "Semilla Heno", "Heno"),
        new(0, "FarmLand", "Semilla Maiz", "Maiz"),
        new(0, "FarmLand", "Semilla Flor", "Flor"),
        new(0, "Flor", "Flor", "Ramo"),
        new(0, "Semillera", "Heno", "Semilla Heno", outputs: 2),
        new(0, "Semillera", "Maiz", "Semilla Maiz", outputs: 2),
        new(0, "Semillera", "Flor", "Semilla Flor", outputs: 2),
        new(0, "Semillera", "Panacea", "Tortilla", outputs: 2),
        new(0, "Panacea", "Panacea", "Medicina"),

        new(1, "Vaca", "Heno", "Leche"),
        new(1, "Gallina", "Maiz", "Huevo"),
        new(1, "abeja", "abeja", "Panal"),
        new(1, "Flor", "abeja", "Miel"),
        new(1, "Panal", "Flor", "Miel"),
        new(1, "Matadero", "Vaca", "Carne"),
        new(1, "Vaca", "Medicina", "Vaca"),
        new(1, "Gallina", "Medicina", "Gallina"),
        new(1, "Criadero", "Vaca", "Vaca", inputs: 2),
        new(1, "Criadero", "Gallina", "Gallina", inputs: 2),

        new(2, "Cocina", "Huevo", "Tortilla"),
        new(2, "Cocina", "Maiz", "Palomitas"),
        new(2, "Caserio", "Leche", "Queso"),
        new(2, "Molino", "Heno", "Harina"),
        new(2, "Horno", "Harina", "Pan"),
        new(2, "Cocina", "Carne", "Hamburguesa"),

        new(3, "Engranaje", "Engranaje", "Blue Prints"),
        new(3, "Blue Prints", "Leche", "Caserio"),
        new(3, "Blue Prints", "Vaca", "Matadero"),
        new(3, "Blue Prints", "Gallina", "Criadero"),
        new(3, "Blue Prints", "Carne", "Cocina"),
        new(3, "Blue Prints", "Semilla Heno", "Molino"),
        new(3, "Blue Prints", "Harina", "Horno"),
        new(3, "Blue Prints", "Heno", "Semillera"),
        new(3, "Blue Prints", "Maiz", "Semillera"),
        new(3, "Blue Prints", "Flor", "Semillera"),

        new(4, "Lago", "Caña", "Carpa"),
        new(4, "Lago", "Caña", "Anguila"),
        new(4, "Lago", "Caña", "Trucha"),
        new(4, "Lago", "Caña", "Esturion"),
        new(4, "Lago", "Caña", "Basura"),
        new(4, "Lago", "Caña", "Tesoro"),
        new(4, "Lago", "Caña", "Ness")
    };

    public static void Complete(GameObject owner, GameObject input, GameObject result)
    {
        if (!owner || !input || !result) return;
        var station = CardLocalizationKeys.GetCardId(owner);
        var item = CardLocalizationKeys.GetCardId(input);
        var product = CardLocalizationKeys.GetCardId(result);
        foreach (var recipe in All)
        {
            if (recipe.station != station || recipe.input != item || recipe.result != product) continue;
            if (recipe.Known) return;
            PlayerPrefs.SetInt(recipe.key, 1);
            PlayerPrefs.Save();
            return;
        }
    }
}
