using System;
using System.Collections.Generic;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    public struct Nutrition
    {
        public double Protein, Fat, Carb, Kcal;
        public Nutrition(double p, double f, double c, double k)
        { Protein = p; Fat = f; Carb = c; Kcal = k; }
    }

    public static class NutritionTable
    {
        private static readonly Dictionary<string, Nutrition> Table =
            new Dictionary<string, Nutrition>
        {
            // Крупы и мука
            { "овсяные хлопья", new Nutrition(12, 6, 62, 350) },
            { "гречка", new Nutrition(13, 3, 68, 340) },
            { "рис", new Nutrition(7, 1, 78, 350) },
            { "мука", new Nutrition(10, 1, 70, 340) },
            { "макароны", new Nutrition(11, 1, 70, 350) },
            { "кукурузная крупа", new Nutrition(8, 1, 71, 330) },
            { "чечевица", new Nutrition(24, 1, 46, 300) },
            { "нут", new Nutrition(19, 6, 49, 340) },
            { "фасоль", new Nutrition(21, 2, 47, 290) },
            { "горох", new Nutrition(20, 2, 50, 300) },
            { "сахар", new Nutrition(0, 0, 100, 400) },
            { "соль", new Nutrition(0, 0, 0, 0) },

            // Консервированные
            { "фасоль консервированная", new Nutrition(7, 0.5, 16, 95) },
            { "фасоль стручковая", new Nutrition(2.5, 0.3, 5, 30) },
            { "горошек консервированный", new Nutrition(5, 0.4, 12, 75) },
            { "кукуруза консервированная", new Nutrition(3, 1.2, 19, 100) },
            { "капуста квашеная", new Nutrition(1.8, 0.1, 4, 20) },
            { "помидоры консервированные", new Nutrition(1, 0.2, 4, 22) },
            { "огурец консервированный", new Nutrition(0.8, 0.1, 2, 12) },

            // Молочное
            { "молоко", new Nutrition(3, 1.5, 5, 45) },
            { "творог", new Nutrition(17, 5, 3, 120) },
            { "сметана", new Nutrition(2.5, 20, 3, 200) },
            { "сыр", new Nutrition(24, 28, 0, 350) },
            { "сыр плавленый", new Nutrition(18, 20, 2, 260) },
            { "сыр творожный", new Nutrition(6, 24, 3, 250) },
            { "кефир", new Nutrition(3, 1, 4, 40) },
            { "йогурт", new Nutrition(4, 1.5, 6, 60) },
            { "йогурт питьевой", new Nutrition(2.8, 1.5, 8, 60) },
            { "сливки", new Nutrition(2.5, 20, 4, 205) },
            { "масло сливочное", new Nutrition(0.5, 82, 1, 750) },
            { "сгущенное молоко", new Nutrition(7, 8, 56, 320) },

            // Мясо
            { "куриное филе", new Nutrition(23, 2, 0, 110) },
            { "индейка", new Nutrition(22, 2, 0, 110) },
            { "говядина", new Nutrition(20, 10, 0, 175) },
            { "свинина", new Nutrition(16, 22, 0, 265) },
            { "баранина", new Nutrition(17, 16, 0, 215) },
            { "фарш", new Nutrition(17, 15, 0, 205) },
            { "печень", new Nutrition(20, 4, 4, 130) },

            // Рыба
            { "рыба", new Nutrition(18, 5, 0, 120) },
            { "рыба копченая", new Nutrition(21, 12, 0, 195) },
            { "сельдь", new Nutrition(17, 15, 0, 205) },
            { "креветки", new Nutrition(20, 2, 0, 100) },
            { "кальмар", new Nutrition(18, 2, 0, 90) },
            { "мидии", new Nutrition(12, 2, 3, 77) },

            // Яйца
            { "яйца", new Nutrition(13, 11, 1, 157) },

            // Овощи
            { "картофель", new Nutrition(2, 0.4, 17, 80) },
            { "морковь", new Nutrition(1.3, 0.1, 7, 35) },
            { "лук", new Nutrition(1.4, 0.2, 9, 42) },
            { "чеснок", new Nutrition(6, 0.5, 30, 145) },
            { "капуста", new Nutrition(1.8, 0.1, 5, 28) },
            { "свекла", new Nutrition(1.5, 0.1, 9, 43) },
            { "огурец", new Nutrition(0.8, 0.1, 3, 15) },
            { "помидор", new Nutrition(1.1, 0.2, 4, 20) },
            { "перец", new Nutrition(1.3, 0.1, 5, 27) },
            { "тыква", new Nutrition(1, 0.1, 5, 26) },
            { "грибы", new Nutrition(3.5, 1, 2, 30) },
            { "овощная смесь", new Nutrition(2, 0.3, 6, 35) },
            { "зелень", new Nutrition(2.5, 0.4, 3, 25) },
            { "томатная паста", new Nutrition(4.8, 0.5, 15, 85) },

            // Фрукты
            { "яблоко", new Nutrition(0.4, 0.4, 10, 47) },
            { "банан", new Nutrition(1.5, 0.5, 21, 95) },
            { "груша", new Nutrition(0.4, 0.3, 11, 47) },
            { "апельсин", new Nutrition(0.9, 0.2, 8, 43) },
            { "лимон", new Nutrition(0.9, 0.1, 3, 34) },
            { "ягоды", new Nutrition(0.7, 0.3, 8, 40) },
            { "изюм", new Nutrition(2.9, 0.6, 66, 280) },

            // Жиры
            { "масло подсолнечное", new Nutrition(0, 100, 0, 900) },
            { "масло оливковое", new Nutrition(0, 100, 0, 900) },

            // Орехи и сладости
            { "орехи", new Nutrition(16, 60, 12, 650) },
            { "арахис", new Nutrition(26, 45, 10, 550) },
            { "мёд", new Nutrition(0.8, 0, 80, 320) },
            { "шоколад", new Nutrition(6, 35, 52, 540) },
            { "какао", new Nutrition(24, 17, 26, 350) },

            // Хлеб
            { "хлеб", new Nutrition(8, 1, 48, 240) },
            { "хлебцы", new Nutrition(11, 2, 65, 320) },

            // Напитки
            { "чай", new Nutrition(0, 0, 0.2, 1) },
            { "кофе", new Nutrition(0.2, 0, 0.3, 2) },
            { "вода", new Nutrition(0, 0, 0, 0) },
            { "сок", new Nutrition(0.5, 0.1, 11, 48) },
            { "компот", new Nutrition(0.2, 0, 10, 42) },
            { "морс", new Nutrition(0.2, 0, 9, 38) },

            // Соусы
            { "кетчуп", new Nutrition(1.5, 0.2, 24, 100) }
        };

        // КЭШ — критично для скорости генерации базы
        private static readonly Dictionary<string, Nutrition> GetCache =
            new Dictionary<string, Nutrition>();

        public static Nutrition Get(string productName)
        {
            if (string.IsNullOrEmpty(productName)) return new Nutrition(0, 0, 0, 0);

            Nutrition cached;
            if (GetCache.TryGetValue(productName, out cached)) return cached;

            string canon = IngredientNormalizer.Normalize(productName);
            Nutrition n;
            if (Table.TryGetValue(canon, out n))
            {
                GetCache[productName] = n;
                return n;
            }

            string low = productName.ToLower();
            foreach (var kv in Table)
                if (low.Contains(kv.Key))
                {
                    GetCache[productName] = kv.Value;
                    return kv.Value;
                }

            var zero = new Nutrition(0, 0, 0, 0);
            GetCache[productName] = zero;
            return zero;
        }

        public static bool HasData(string productName)
        {
            if (string.IsNullOrEmpty(productName)) return false;
            string canon = IngredientNormalizer.Normalize(productName);
            return Table.ContainsKey(canon);
        }

        public static void ApplyTo(Recipe r)
        {
            if (r == null || r.Ingredients == null) return;

            double p = 0, f = 0, c = 0, k = 0;
            foreach (var ing in r.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                var n = Get(ing.ProductName);
                double mult = ing.AmountGrams / 100.0;
                p += n.Protein * mult;
                f += n.Fat * mult;
                c += n.Carb * mult;
                k += n.Kcal * mult;
            }

            int portions = r.Portions > 0 ? r.Portions : 1;
            r.Proteins = Math.Round(p / portions);
            r.Fats = Math.Round(f / portions);
            r.Carbs = Math.Round(c / portions);
            r.Calories = Math.Round(k / portions);

            if (r.Calories <= 0) r.Calories = 1;

            r.ContainsAllergens = AllergyInfo.DetectInRecipe(r);
        }

        public static List<string> MissingIn(Recipe r)
        {
            var missing = new List<string>();
            if (r == null || r.Ingredients == null) return missing;
            foreach (var ing in r.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                if (!HasData(ing.ProductName))
                    missing.Add(IngredientNormalizer.DisplayName(ing.ProductName));
            }
            return missing;
        }

        public static int Count()
        {
            return Table.Count;
        }
    }
}