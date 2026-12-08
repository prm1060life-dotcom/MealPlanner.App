using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public enum StoragePlace { Pantry, Fridge, Freezer }

    public class PantryItem
    {
        public string Name { get; set; }
        public string Canonical { get; set; }
        public double AmountGrams { get; set; }
        public DateTime AddedAt { get; set; } = DateTime.Now;
        public double RemainingGrams { get; set; }

        public DateTime? ExpiresAt { get; set; }
        public StoragePlace Place { get; set; } = StoragePlace.Pantry;

        public int DaysLeft
        {
            get
            {
                if (!ExpiresAt.HasValue) return 9999;
                return (int)(ExpiresAt.Value.Date - DateTime.Today).TotalDays;
            }
        }

        public bool IsExpired { get { return ExpiresAt.HasValue && DaysLeft < 0; } }
        public bool IsExpiringSoon { get { return ExpiresAt.HasValue && DaysLeft >= 0 && DaysLeft <= 2; } }

        public string AmountText
        {
            get
            {
                double v = AmountGrams;
                return v >= 1000 ? (v / 1000.0).ToString("0.##") + " кг" : v.ToString("F0") + " г";
            }
        }

        public string ExpiryText
        {
            get
            {
                if (!ExpiresAt.HasValue) return "";
                int d = DaysLeft;
                if (d < 0) return "⛔ испорчено";
                if (d == 0) return "🔴 сегодня последний день";
                if (d == 1) return "🟠 остался 1 день";
                if (d <= 2) return "🟡 осталось " + d + " дн.";
                if (d <= 7) return "до " + ExpiresAt.Value.ToString("dd.MM");
                return "до " + ExpiresAt.Value.ToString("dd.MM.yyyy");
            }
        }

        public string PlaceIcon
        {
            get
            {
                switch (Place)
                {
                    case StoragePlace.Fridge: return "❄️";
                    case StoragePlace.Freezer: return "🧊";
                    default: return "📦";
                }
            }
        }

        public string PlaceName
        {
            get
            {
                switch (Place)
                {
                    case StoragePlace.Fridge: return "Холодильник";
                    case StoragePlace.Freezer: return "Морозилка";
                    default: return "Шкаф";
                }
            }
        }
    }

    // ============================================================
    // ВЗАИМОЗАМЕНЯЕМЫЕ ПРОДУКТЫ
    // ============================================================
    public static class ProductSubstitutes
    {
        private static readonly Dictionary<string, string[]> Map =
            new Dictionary<string, string[]>
        {
            { "масло подсолнечное", new[] { "масло оливковое" } },
            { "масло оливковое", new[] { "масло подсолнечное" } },
            { "сметана", new[] { "йогурт" } },
            { "йогурт", new[] { "сметана" } },
            { "сливки", new[] { "молоко" } },
            { "гречка", new[] { "рис", "макароны" } },
            { "рис", new[] { "гречка", "макароны" } },
            { "макароны", new[] { "рис", "гречка" } },
            { "лук", new[] { "зелень" } },
            { "лимон", new[] { "сок" } }
        };

        private static readonly Dictionary<string, double> Ratio =
            new Dictionary<string, double>
        {
            { "масло подсолнечное|масло оливковое", 1.0 },
            { "масло оливковое|масло подсолнечное", 1.0 },
            { "сметана|йогурт", 1.2 },
            { "йогурт|сметана", 0.85 },
            { "сливки|молоко", 1.5 },
            { "гречка|рис", 1.0 },
            { "гречка|макароны", 1.1 },
            { "рис|гречка", 1.0 },
            { "рис|макароны", 1.1 },
            { "макароны|рис", 0.9 },
            { "макароны|гречка", 0.9 },
            { "лук|зелень", 0.5 },
            { "лимон|сок", 1.5 }
        };

        public static List<string> GetSubstitutes(string canonical)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(canonical)) return list;
            string[] subs;
            if (Map.TryGetValue(canonical, out subs))
                foreach (var s in subs) list.Add(s);
            return list;
        }

        public static double GetSubstituteRatio(string from, string to)
        {
            string key = from + "|" + to;
            double r;
            if (Ratio.TryGetValue(key, out r)) return r;
            return 1.0;
        }

        public static bool HasSubstituteIn(string canonical, Dictionary<string, double> pantry)
        {
            if (pantry == null || string.IsNullOrWhiteSpace(canonical)) return false;
            var subs = GetSubstitutes(canonical);
            foreach (var s in subs)
            {
                double have;
                if (pantry.TryGetValue(s, out have) && have > 0) return true;
            }
            return false;
        }

        public static double AvailableWithSubstitutes(string canonical, Dictionary<string, double> pantry)
        {
            if (pantry == null || string.IsNullOrWhiteSpace(canonical)) return 0;

            double total = 0;
            double direct;
            if (pantry.TryGetValue(canonical, out direct)) total += direct;

            var subs = GetSubstitutes(canonical);
            foreach (var s in subs)
            {
                double have;
                if (!pantry.TryGetValue(s, out have) || have <= 0) continue;
                double ratio = GetSubstituteRatio(canonical, s);
                if (ratio <= 0) ratio = 1.0;
                total += have / ratio;
            }
            return total;
        }

        public static void Consume(string canonical, double amount, Dictionary<string, double> pantry)
        {
            if (pantry == null || amount <= 0) return;

            double left = amount;

            double direct;
            if (pantry.TryGetValue(canonical, out direct) && direct > 0)
            {
                double take = Math.Min(direct, left);
                pantry[canonical] = direct - take;
                left -= take;
            }

            if (left <= 0.01) return;

            var subs = GetSubstitutes(canonical);
            foreach (var s in subs)
            {
                if (left <= 0.01) break;
                double have;
                if (!pantry.TryGetValue(s, out have) || have <= 0) continue;

                double ratio = GetSubstituteRatio(canonical, s);
                if (ratio <= 0) ratio = 1.0;

                double needActual = left * ratio;
                double take = Math.Min(have, needActual);
                pantry[s] = have - take;
                left -= take / ratio;
            }
        }
    }

    // ============================================================
    // СРОКИ ХРАНЕНИЯ
    // ============================================================
    public static class ShelfLife
    {
        private static readonly Dictionary<string, int> FridgeDays =
            new Dictionary<string, int>
        {
            { "молоко", 5 }, { "творог", 3 }, { "сметана", 7 }, { "сыр", 14 },
            { "сыр плавленый", 10 }, { "сыр творожный", 7 },
            { "кефир", 7 }, { "йогурт", 7 }, { "йогурт питьевой", 7 },
            { "сливки", 5 }, { "масло сливочное", 30 },
            { "куриное филе", 2 }, { "индейка", 2 }, { "говядина", 2 }, { "свинина", 2 },
            { "баранина", 2 }, { "фарш", 1 }, { "печень", 1 },
            { "рыба", 2 }, { "креветки", 2 }, { "кальмар", 2 }, { "мидии", 2 },
            { "сельдь", 5 }, { "рыба копченая", 10 },
            { "яйца", 25 },
            { "огурец", 7 }, { "помидор", 7 }, { "капуста", 30 }, { "морковь", 21 },
            { "свекла", 30 }, { "грибы", 5 }, { "зелень", 5 }, { "перец", 10 },
            { "овощная смесь", 7 }, { "фасоль стручковая", 7 },
            { "капуста квашеная", 30 }, { "огурец консервированный", 180 },
            { "помидоры консервированные", 180 },
            { "яблоко", 30 }, { "банан", 5 }, { "груша", 10 }, { "апельсин", 21 },
            { "лимон", 30 }, { "ягоды", 3 },
            { "хлеб", 5 }, { "хлебцы", 30 }, { "тыква", 30 },
            { "сок", 7 }, { "компот", 3 }, { "морс", 3 }
        };

        private static readonly Dictionary<string, int> PantryDays =
            new Dictionary<string, int>
        {
            { "гречка", 365 }, { "рис", 365 }, { "мука", 180 }, { "сахар", 730 },
            { "соль", 1095 }, { "макароны", 365 }, { "чечевица", 365 },
            { "нут", 365 }, { "фасоль", 365 }, { "горох", 365 },
            { "кукурузная крупа", 365 }, { "овсяные хлопья", 180 },
            { "масло подсолнечное", 180 }, { "масло оливковое", 180 },
            { "томатная паста", 365 }, { "кетчуп", 180 },
            { "орехи", 180 }, { "арахис", 180 }, { "мёд", 730 },
            { "шоколад", 180 }, { "какао", 365 }, { "изюм", 365 },
            { "картофель", 60 }, { "лук", 60 }, { "чеснок", 90 },
            { "сгущенное молоко", 365 },
            { "фасоль консервированная", 730 }, { "горошек консервированный", 730 },
            { "кукуруза консервированная", 730 },
            { "чай", 730 }, { "кофе", 365 }, { "вода", 365 },
            { "хлебцы", 180 }
        };

        public static void Apply(PantryItem item)
        {
            if (item == null || string.IsNullOrEmpty(item.Canonical)) return;
            string c = item.Canonical.ToLower();

            int days;
            if (FridgeDays.TryGetValue(c, out days))
            {
                item.Place = StoragePlace.Fridge;
                item.ExpiresAt = item.AddedAt.Date.AddDays(days);
                return;
            }
            if (PantryDays.TryGetValue(c, out days))
            {
                item.Place = StoragePlace.Pantry;
                item.ExpiresAt = item.AddedAt.Date.AddDays(days);
                return;
            }

            if (c.Contains("ягод") || c.Contains("овощная смесь"))
            {
                item.Place = StoragePlace.Freezer;
                item.ExpiresAt = item.AddedAt.Date.AddDays(180);
                return;
            }

            item.Place = StoragePlace.Pantry;
            item.ExpiresAt = item.AddedAt.Date.AddDays(30);
        }

        public static int DefaultDays(string canonical, StoragePlace place)
        {
            if (place == StoragePlace.Freezer) return 180;
            if (string.IsNullOrEmpty(canonical)) return place == StoragePlace.Fridge ? 5 : 30;

            string c = canonical.ToLower();
            int d;
            if (place == StoragePlace.Fridge && FridgeDays.TryGetValue(c, out d)) return d;
            if (PantryDays.TryGetValue(c, out d)) return d;
            return place == StoragePlace.Fridge ? 5 : 30;
        }
    }

    // ============================================================
    // РАБОТА С КЛАДОВКОЙ
    // ============================================================
    public static class PantryHelper
    {
        public static bool Has(List<PantryItem> pantry, string ingredientName)
        {
            if (pantry == null || pantry.Count == 0) return false;
            string canon = IngredientNormalizer.Normalize(ingredientName);

            foreach (var p in pantry)
                if (p != null && p.Canonical == canon && p.AmountGrams > 0 && !p.IsExpired)
                    return true;

            var subs = ProductSubstitutes.GetSubstitutes(canon);
            foreach (var s in subs)
                foreach (var p in pantry)
                    if (p != null && p.Canonical == s && p.AmountGrams > 0 && !p.IsExpired)
                        return true;

            return false;
        }

        public static double AmountOf(List<PantryItem> pantry, string canonical)
        {
            if (pantry == null) return 0;
            double sum = 0;

            foreach (var p in pantry)
                if (p != null && p.Canonical == canonical && !p.IsExpired)
                    sum += p.AmountGrams;

            var subs = ProductSubstitutes.GetSubstitutes(canonical);
            foreach (var s in subs)
            {
                double ratio = ProductSubstitutes.GetSubstituteRatio(canonical, s);
                if (ratio <= 0) ratio = 1.0;
                foreach (var p in pantry)
                    if (p != null && p.Canonical == s && !p.IsExpired)
                        sum += p.AmountGrams / ratio;
            }

            return sum;
        }

        public static double Coverage(List<PantryItem> pantry, Recipe recipe)
        {
            if (pantry == null || pantry.Count == 0) return 0;
            if (recipe == null || recipe.Ingredients == null || recipe.Ingredients.Count == 0) return 0;

            int have = 0, total = 0;
            foreach (var ing in recipe.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                total++;
                if (Has(pantry, ing.ProductName)) have++;
            }
            return total > 0 ? (double)have / total : 0;
        }

        public static double NeedToBuy(List<PantryItem> pantry, string canonical, double neededGrams)
        {
            double have = AmountOf(pantry, canonical);
            double need = neededGrams - have;
            return need > 0 ? need : 0;
        }

        public static Dictionary<string, double> ToDict(List<PantryItem> pantry)
        {
            var d = new Dictionary<string, double>();
            if (pantry == null) return d;
            foreach (var p in pantry)
            {
                if (p == null || string.IsNullOrEmpty(p.Canonical) || p.IsExpired) continue;
                if (d.ContainsKey(p.Canonical)) d[p.Canonical] += p.AmountGrams;
                else d[p.Canonical] = p.AmountGrams;
            }
            return d;
        }

        public static double ExpiryBonus(List<PantryItem> pantry, Recipe recipe)
        {
            if (pantry == null || recipe == null || recipe.Ingredients == null) return 0;

            double bonus = 0;
            foreach (var ing in recipe.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                string canon = IngredientNormalizer.Normalize(ing.ProductName);

                foreach (var p in pantry)
                {
                    if (p == null || p.Canonical != canon || p.AmountGrams <= 0) continue;
                    if (!p.ExpiresAt.HasValue) continue;
                    int d = p.DaysLeft;
                    if (d < 0) continue;

                    if (d == 0) bonus += 30;
                    else if (d == 1) bonus += 25;
                    else if (d <= 2) bonus += 18;
                    else if (d <= 3) bonus += 12;
                    else if (d <= 5) bonus += 6;
                    break;
                }
            }
            return bonus;
        }

        public static List<PantryItem> ExpiringSoon(List<PantryItem> pantry, int days)
        {
            var list = new List<PantryItem>();
            if (pantry == null) return list;
            foreach (var p in pantry)
                if (p != null && p.ExpiresAt.HasValue && p.DaysLeft >= 0 &&
                    p.DaysLeft <= days && p.AmountGrams > 0)
                    list.Add(p);
            list.Sort((a, b) => a.DaysLeft.CompareTo(b.DaysLeft));
            return list;
        }

        public static List<PantryItem> Expired(List<PantryItem> pantry)
        {
            var list = new List<PantryItem>();
            if (pantry == null) return list;
            foreach (var p in pantry)
                if (p != null && p.IsExpired && p.AmountGrams > 0) list.Add(p);
            return list;
        }

        // Списать продукт с учётом заменителей
        public static void Consume(List<PantryItem> pantry, string canonical, double grams)
        {
            if (pantry == null || grams <= 0) return;
            double left = grams;

            var direct = new List<PantryItem>();
            foreach (var p in pantry)
                if (p != null && p.Canonical == canonical && p.AmountGrams > 0 && !p.IsExpired)
                    direct.Add(p);
            direct.Sort((a, b) => a.DaysLeft.CompareTo(b.DaysLeft));

            foreach (var p in direct)
            {
                if (left <= 0.01) break;
                double take = Math.Min(p.AmountGrams, left);
                p.AmountGrams -= take;
                p.RemainingGrams = p.AmountGrams;
                left -= take;
            }

            if (left <= 0.01) return;

            var subs = ProductSubstitutes.GetSubstitutes(canonical);
            foreach (var s in subs)
            {
                if (left <= 0.01) break;
                double ratio = ProductSubstitutes.GetSubstituteRatio(canonical, s);
                if (ratio <= 0) ratio = 1.0;

                var alt = new List<PantryItem>();
                foreach (var p in pantry)
                    if (p != null && p.Canonical == s && p.AmountGrams > 0 && !p.IsExpired)
                        alt.Add(p);
                alt.Sort((a, b) => a.DaysLeft.CompareTo(b.DaysLeft));

                foreach (var p in alt)
                {
                    if (left <= 0.01) break;
                    double needActual = left * ratio;
                    double take = Math.Min(p.AmountGrams, needActual);
                    p.AmountGrams -= take;
                    p.RemainingGrams = p.AmountGrams;
                    left -= take / ratio;
                }
            }
        }
    }
}