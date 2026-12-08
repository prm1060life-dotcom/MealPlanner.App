using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    // Профиль блюда для сравнения
    public class DishSignature
    {
        public DishCategory Category { get; set; }
        public DishRole Role { get; set; }
        public HashSet<string> MainIngredients { get; set; } = new HashSet<string>();
        public string CookingMethod { get; set; } = "";
        public bool IsSoviet { get; set; }
        public int RecipeId { get; set; }
    }

    public static class RecipeSimilarity
    {
        private static readonly Dictionary<int, DishSignature> Cache =
            new Dictionary<int, DishSignature>();

        // Способы готовки
        private static readonly string[] Methods =
        {
            "запеч", "тушен", "жарен", "отварн", "паров", "припущен",
            "фритюр", "копчен", "сырой", "квашен"
        };

        public static DishSignature GetSignature(Recipe r)
        {
            if (r == null) return new DishSignature();

            DishSignature cached;
            if (Cache.TryGetValue(r.Id, out cached)) return cached;

            var sig = new DishSignature
            {
                RecipeId = r.Id,
                Category = DishCategories.Detect(r.Title),
                Role = DishCompatibility.DetectRole(r.Title),
                IsSoviet = r.SuitableDiets != null && r.SuitableDiets.Contains(DietType.Soviet)
            };

            // Способ готовки из названия
            string t = r.Title.ToLower();
            foreach (var m in Methods)
                if (t.Contains(m)) { sig.CookingMethod = m; break; }

            // Основные ингредиенты (канонические)
            if (r.Ingredients != null)
            {
                foreach (var ing in r.Ingredients)
                {
                    if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                    string canon = IngredientNormalizer.Normalize(ing.ProductName);
                    if (canon.Length > 0) sig.MainIngredients.Add(canon);
                }
            }

            Cache[r.Id] = sig;
            return sig;
        }

        // Схожесть двух блюд (0..~30)
        public static double Similarity(DishSignature a, DishSignature b)
        {
            if (a == null || b == null) return 0;
            if (a.RecipeId == b.RecipeId) return 100;   // то же блюдо

            double score = 0;

            // Категория
            if (a.Category == b.Category && a.Category != DishCategory.Other) score += 3;

            // Роль в приёме
            if (a.Role == b.Role && a.Role != DishRole.Other) score += 2;

            // Способ готовки
            if (!string.IsNullOrEmpty(a.CookingMethod) &&
                a.CookingMethod == b.CookingMethod) score += 2;

            // Кухня
            if (a.IsSoviet && b.IsSoviet) score += 1;

            // Пересечение ингредиентов — самый весомый признак
            int common = 0;
            foreach (var ing in a.MainIngredients)
                if (b.MainIngredients.Contains(ing)) common++;
            score += common * 4;

            return score;
        }

        // Максимальная схожесть блюда с любым из избранных
        public static double MaxSimilarityToFavorites(Recipe candidate,
            List<DishSignature> favoriteSignatures)
        {
            if (candidate == null || favoriteSignatures == null || favoriteSignatures.Count == 0)
                return 0;

            var sig = GetSignature(candidate);
            double best = 0;
            foreach (var fav in favoriteSignatures)
            {
                double s = Similarity(sig, fav);
                if (s > best) best = s;
            }
            return best;
        }

        // Бонус за похожесть на избранное (отрицательный = лучше)
        public static double SimilarityBonus(Recipe candidate,
            List<DishSignature> favoriteSignatures)
        {
            double sim = MaxSimilarityToFavorites(candidate, favoriteSignatures);
            if (sim <= 0) return 0;
            if (sim >= 100) return 0;   // само избранное обрабатывается отдельно
            return -Math.Min(sim * 0.8, 18);
        }

        // Собрать сигнатуры избранных блюд
        public static List<DishSignature> BuildFavoriteSignatures(
            List<int> favoriteIds, List<Recipe> allRecipes)
        {
            var list = new List<DishSignature>();
            if (favoriteIds == null || allRecipes == null) return list;

            var ids = new HashSet<int>(favoriteIds);
            foreach (var r in allRecipes)
                if (ids.Contains(r.Id)) list.Add(GetSignature(r));

            return list;
        }

        // Найти похожие блюда (для ручного выбора)
        public static List<Recipe> FindSimilar(Recipe source, List<Recipe> pool, int take)
        {
            var result = new List<KeyValuePair<double, Recipe>>();
            if (source == null || pool == null) return new List<Recipe>();

            var srcSig = GetSignature(source);
            foreach (var r in pool)
            {
                if (r.Id == source.Id) continue;
                double sim = Similarity(srcSig, GetSignature(r));
                if (sim > 0) result.Add(new KeyValuePair<double, Recipe>(sim, r));
            }

            result.Sort((a, b) => b.Key.CompareTo(a.Key));
            var top = new List<Recipe>();
            for (int i = 0; i < Math.Min(take, result.Count); i++)
                top.Add(result[i].Value);
            return top;
        }

        // Очистить кэш (при перезагрузке рецептов)
        public static void ClearCache()
        {
            Cache.Clear();
        }

        // Человекочитаемое объяснение похожести
        public static string ExplainSimilarity(Recipe a, Recipe b)
        {
            var sa = GetSignature(a);
            var sb = GetSignature(b);
            var reasons = new List<string>();

            if (sa.Category == sb.Category && sa.Category != DishCategory.Other)
                reasons.Add("та же категория (" + DishCategories.Title(sa.Category) + ")");

            var common = new List<string>();
            foreach (var ing in sa.MainIngredients)
                if (sb.MainIngredients.Contains(ing)) common.Add(ing);
            if (common.Count > 0)
                reasons.Add("общие продукты: " + string.Join(", ", common));

            if (!string.IsNullOrEmpty(sa.CookingMethod) && sa.CookingMethod == sb.CookingMethod)
                reasons.Add("одинаковый способ готовки");

            if (reasons.Count == 0) return "";
            return string.Join("; ", reasons);
        }
    }
}