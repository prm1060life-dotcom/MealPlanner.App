using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public enum FishType { Any, White, Red }

    public static class FishHelper
    {
        private static readonly string[] RedFish =
        {
            "семга", "сёмга", "лосось", "форель", "кета", "горбуша", "нерка",
            "кижуч", "чавыча", "сима", "salmon", "trout"
        };

        private static readonly string[] WhiteFish =
        {
            "треска", "минтай", "хек", "судак", "окунь", "тилапия", "камбала",
            "пикша", "путассу", "мойва", "килька", "ставрида", "сайра",
            "щука", "карп", "сазан", "толстолобик", "сом", "налим", "пангасиус",
            "cod", "pollock", "hake", "скумбрия", "сельдь", "селедка"
        };

        public static FishType Detect(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return FishType.Any;
            string t = text.ToLower();

            foreach (var w in RedFish) if (t.Contains(w)) return FishType.Red;
            foreach (var w in WhiteFish) if (t.Contains(w)) return FishType.White;

            return FishType.Any;
        }

        public static string Title(FishType type)
        {
            switch (type)
            {
                case FishType.White: return "Белая рыба";
                case FishType.Red: return "Красная рыба";
                default: return "Любая рыба";
            }
        }

        public static string Icon(FishType type)
        {
            switch (type)
            {
                case FishType.White: return "🐟";
                case FishType.Red: return "🍣";
                default: return "🐠";
            }
        }

        // Разрешено ли блюдо при заданных исключениях
        public static bool IsAllowed(string recipeTitle, bool excludeWhite, bool excludeRed)
        {
            if (!excludeWhite && !excludeRed) return true;

            var type = Detect(recipeTitle);
            if (type == FishType.Any)
            {
                // Если в названии просто "рыба" — проверяем ингредиенты отдельно
                return true;
            }

            if (excludeWhite && type == FishType.White) return false;
            if (excludeRed && type == FishType.Red) return false;
            return true;
        }

        // Проверка по ингредиентам тоже
        public static bool RecipeAllowed(Recipe r, bool excludeWhite, bool excludeRed)
        {
            if (r == null) return true;
            if (!excludeWhite && !excludeRed) return true;

            if (!IsAllowed(r.Title, excludeWhite, excludeRed)) return false;

            if (r.Ingredients != null)
            {
                foreach (var ing in r.Ingredients)
                {
                    if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                    if (!IsAllowed(ing.ProductName, excludeWhite, excludeRed)) return false;
                }
            }
            return true;
        }
    }
}