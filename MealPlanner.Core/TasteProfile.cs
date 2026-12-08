using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public class TasteProfile
    {
        // Категории которые нравятся
        public List<DishCategory> LikedCategories { get; set; } = new List<DishCategory>();

        // Категории которые не нравятся
        public List<DishCategory> DislikedCategories { get; set; } = new List<DishCategory>();

        // Что хочет чаще
        public List<DishCategory> OftenCategories { get; set; } = new List<DishCategory>();

        // Что хочет реже
        public List<DishCategory> RarelyCategories { get; set; } = new List<DishCategory>();

        // Конкретные нелюбимые рецепты
        public List<int> DislikedRecipeIds { get; set; } = new List<int>();

        // Индивидуальная частота для конкретных рецептов
        public Dictionary<int, FrequencyPreference> RecipeFrequency { get; set; }
            = new Dictionary<int, FrequencyPreference>();

        // Опрос пройден
        public bool SurveyCompleted { get; set; }

        public DateTime? SurveyDate { get; set; }

        public FrequencyPreference GetRecipeFrequency(int recipeId)
        {
            if (RecipeFrequency == null) return FrequencyPreference.Normal;
            FrequencyPreference f;
            return RecipeFrequency.TryGetValue(recipeId, out f) ? f : FrequencyPreference.Normal;
        }

        public void SetRecipeFrequency(int recipeId, FrequencyPreference freq)
        {
            if (RecipeFrequency == null) RecipeFrequency = new Dictionary<int, FrequencyPreference>();
            if (freq == FrequencyPreference.Normal)
            {
                if (RecipeFrequency.ContainsKey(recipeId)) RecipeFrequency.Remove(recipeId);
            }
            else RecipeFrequency[recipeId] = freq;
        }

        public bool IsDisliked(int recipeId)
        {
            return DislikedRecipeIds != null && DislikedRecipeIds.Contains(recipeId);
        }

        public void ToggleDislike(int recipeId)
        {
            if (DislikedRecipeIds == null) DislikedRecipeIds = new List<int>();
            if (DislikedRecipeIds.Contains(recipeId)) DislikedRecipeIds.Remove(recipeId);
            else DislikedRecipeIds.Add(recipeId);
        }
    }

    public static class DishCategories
    {
        public static string Title(DishCategory c)
        {
            switch (c)
            {
                case DishCategory.Soups: return "Супы";
                case DishCategory.Porridge: return "Каши";
                case DishCategory.Meat: return "Мясные блюда";
                case DishCategory.Fish: return "Рыба и морепродукты";
                case DishCategory.Pasta: return "Паста и макароны";
                case DishCategory.Salads: return "Салаты";
                case DishCategory.Curd: return "Творожное";
                case DishCategory.Vegetables: return "Овощные блюда";
                case DishCategory.Bakery: return "Выпечка";
                case DishCategory.Eggs: return "Яйца и омлеты";
                default: return "Другое";
            }
        }

        public static string Icon(DishCategory c)
        {
            switch (c)
            {
                case DishCategory.Soups: return "🍜";
                case DishCategory.Porridge: return "🥣";
                case DishCategory.Meat: return "🥩";
                case DishCategory.Fish: return "🐟";
                case DishCategory.Pasta: return "🍝";
                case DishCategory.Salads: return "🥗";
                case DishCategory.Curd: return "🥛";
                case DishCategory.Vegetables: return "🥬";
                case DishCategory.Bakery: return "🥞";
                case DishCategory.Eggs: return "🍳";
                default: return "🍽";
            }
        }

        public static DishCategory[] All()
        {
            return new[]
            {
                DishCategory.Soups, DishCategory.Porridge, DishCategory.Meat,
                DishCategory.Fish, DishCategory.Pasta, DishCategory.Salads,
                DishCategory.Curd, DishCategory.Vegetables, DishCategory.Bakery,
                DishCategory.Eggs
            };
        }

        // Определяем категорию рецепта по названию
        public static DishCategory Detect(string title)
        {
            if (string.IsNullOrEmpty(title)) return DishCategory.Other;
            string t = title.ToLower();

            if (Contains(t, "суп", "борщ", "рассольник", "солянк", "харчо", "уха", "бульон", "щи ", "свекольник"))
                return DishCategory.Soups;
            if (Contains(t, "каша", "овсян", "геркулес", "манн", "пшен", "перлов", "гречневая каша"))
                return DishCategory.Porridge;
            if (Contains(t, "салат", "винегрет", "хумус", "чука"))
                return DishCategory.Salads;
            if (Contains(t, "сырник", "творог", "запеканк", "вареник"))
                return DishCategory.Curd;
            if (Contains(t, "блин", "оладь", "пирог", "булоч", "шарлотк", "печень", "кекс", "торт"))
                return DishCategory.Bakery;
            if (Contains(t, "омлет", "яичниц", "яйц"))
                return DishCategory.Eggs;
            if (Contains(t, "рыб", "форель", "семг", "лосос", "треск", "сельд", "тунец",
                          "минтай", "хек", "скумбр", "карп", "судак", "креветк", "кальмар", "мидии"))
                return DishCategory.Fish;
            if (Contains(t, "паста", "макарон", "спагетти", "лазань", "болоньезе", "вермишел"))
                return DishCategory.Pasta;
            if (Contains(t, "кури", "говядин", "свинин", "баранин", "телятин", "котлет",
                          "тефтел", "фарш", "мясо", "индейк", "гуляш", "бефстроганов", "голубц", "ёжик", "ежик"))
                return DishCategory.Meat;
            if (Contains(t, "овощ", "рагу", "капуст", "кабачк", "баклажан", "картоф", "гриб", "морков", "свекл"))
                return DishCategory.Vegetables;

            return DishCategory.Other;
        }

        private static bool Contains(string text, params string[] words)
        {
            foreach (var w in words) if (text.Contains(w)) return true;
            return false;
        }

        // Бонус/штраф за предпочтения категории
        public static double Score(DishCategory cat, TasteProfile taste)
        {
            if (taste == null) return 0;
            double s = 0;

            if (taste.DislikedCategories != null && taste.DislikedCategories.Contains(cat)) s += 60;
            if (taste.LikedCategories != null && taste.LikedCategories.Contains(cat)) s -= 10;
            if (taste.OftenCategories != null && taste.OftenCategories.Contains(cat)) s -= 12;
            if (taste.RarelyCategories != null && taste.RarelyCategories.Contains(cat)) s += 15;

            return s;
        }

        // Бонус/штраф за конкретный рецепт
        public static double RecipeScore(Recipe r, TasteProfile taste)
        {
            if (taste == null || r == null) return 0;

            // Нелюбимое блюдо — почти исключаем
            if (taste.IsDisliked(r.Id)) return 200;

            double s = Score(Detect(r.Title), taste);

            var freq = taste.GetRecipeFrequency(r.Id);
            switch (freq)
            {
                case FrequencyPreference.Often: s -= 15; break;
                case FrequencyPreference.Rarely: s += 20; break;
                case FrequencyPreference.Never: s += 200; break;
            }
            return s;
        }
    }
}