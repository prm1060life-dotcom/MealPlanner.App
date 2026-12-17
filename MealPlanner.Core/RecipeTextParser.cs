using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MealPlanner.Core
{
    public static class RecipeTextParser
    {
        private static readonly Regex AmountRegex = new Regex(
            @"(\d+(?:[.,]\d+)?)\s*(кг|граммов|грамм|гр|г|литра|литров|литр|мл|л|штук|штуки|шт|ст\.\s*л\.?|ст\s*л|столовая|столовые|столовых|ч\.\s*л\.?|ч\s*л|чайная|чайные|чайных|стакана|стакан|щепотки|щепотка|зубчика|зубчик|пучок|пакетик)",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex PortionsRegex = new Regex(@"(\d+)\s*порци", RegexOptions.IgnoreCase);
        private static readonly Regex TimeRegex = new Regex(@"(\d+)\s*мин", RegexOptions.IgnoreCase);
        private static readonly Regex BulletRegex = new Regex(@"^\s*(?:\d+[.)]|[-•*])\s*");

        public static Recipe Parse(string text)
        {
            var r = new Recipe { Title = "", Portions = 2, CookTimeMinutes = 20, ImageUrl = "" };
            if (string.IsNullOrWhiteSpace(text)) return r;

            var pm = PortionsRegex.Match(text);
            if (pm.Success)
            {
                int p;
                if (int.TryParse(pm.Groups[1].Value, out p) && p >= 1 && p <= 20) r.Portions = p;
            }
            var tm = TimeRegex.Match(text);
            if (tm.Success)
            {
                int t;
                if (int.TryParse(tm.Groups[1].Value, out t) && t >= 1 && t <= 600) r.CookTimeMinutes = t;
            }

            var lines = text.Replace("\r", "").Split('\n');
            int mode = 0; // 0 авто, 1 ингредиенты, 2 шаги
            var steps = new List<string>();

            foreach (var raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                string low = line.ToLower();

                if (IsIngredientHeader(low)) { mode = 1; continue; }
                if (IsStepHeader(low)) { mode = 2; continue; }

                if (mode == 2) { steps.Add(BulletRegex.Replace(line, "")); continue; }

                Ingredient ing;
                if (TryIngredient(line, out ing))
                {
                    r.Ingredients.Add(ing);
                    if (mode == 0) mode = 1;
                    continue;
                }

                if (mode == 1)
                {
                    if (line.Length > 30) { mode = 2; steps.Add(BulletRegex.Replace(line, "")); }
                    continue;
                }

                if (r.Title.Length == 0) { r.Title = line; continue; }
                steps.Add(BulletRegex.Replace(line, ""));
                mode = 2;
            }

            if (r.Title.Length == 0) r.Title = "Мой рецепт";
            r.Instructions = string.Join(Environment.NewLine, steps).Trim();
            return r;
        }

        private static bool IsIngredientHeader(string low)
        {
            return low.Contains("ингредиент") || low.Contains("состав") ||
                   low.Contains("продукты") || low.Contains("понадобится") || low.Contains("нам нужно");
        }

        private static bool IsStepHeader(string low)
        {
            return low.Contains("приготовление") || low.Contains("способ") ||
                   low.Contains("инструкция") || low.Contains("как готовить") ||
                   low.Contains("шаги") || low.Contains("процесс");
        }

        private static bool TryIngredient(string line, out Ingredient ing)
        {
            ing = null;
            string clean = BulletRegex.Replace(line, "").Trim();
            if (clean.Length == 0) return false;

            var m = AmountRegex.Match(clean);
            if (m.Success)
            {
                double n;
                if (!double.TryParse(m.Groups[1].Value.Replace(',', '.'),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out n) || n <= 0) return false;

                string name = clean.Substring(0, m.Index).Trim().TrimEnd('—', '–', '-', ':', ' ');
                if (name.Length == 0)
                    name = clean.Substring(m.Index + m.Length).Trim().TrimStart('—', '–', '-', ' ');
                name = name.Trim();
                if (name.Length < 2) return false;

                string canon = IngredientNormalizer.Normalize(name);
                double grams = ToGrams(UnitKind(m.Groups[2].Value), n, canon);
                if (grams <= 0) return false;

                ing = new Ingredient { ProductName = name, AmountGrams = Math.Round(grams, 1), IsOptional = false };
                return true;
            }

            string low = clean.ToLower();
            if (low.Contains("по вкусу") || low.Contains("щепотк"))
            {
                int idx = low.IndexOf("по вкусу");
                if (idx < 0) idx = low.IndexOf("щепотк");
                string name = clean.Substring(0, idx).Trim().TrimEnd('—', '–', '-', ':', ' ');
                if (name.Length < 2) return false;
                ing = new Ingredient { ProductName = name, AmountGrams = 5, IsOptional = true };
                return true;
            }
            return false;
        }

        private static string UnitKind(string u)
        {
            u = u.ToLower().Replace('ё', 'е').Replace(" ", "");
            if (u.StartsWith("кг")) return "kg";
            if (u.StartsWith("стакан")) return "cup";
            if (u.StartsWith("ст")) return "tbsp";
            if (u.StartsWith("ч")) return "tsp";
            if (u.StartsWith("шт")) return "pcs";
            if (u == "мл") return "ml";
            if (u.StartsWith("л")) return "l";
            if (u.StartsWith("щепот")) return "pinch";
            if (u.StartsWith("зубчик")) return "clove";
            if (u.StartsWith("пучок")) return "bunch";
            if (u.StartsWith("пакетик")) return "packet";
            return "g";
        }

        private static readonly Dictionary<string, double> Piece = new Dictionary<string, double>
        {
            { "яйца", 60 }, { "картофель", 100 }, { "лук", 80 }, { "морковь", 80 },
            { "помидор", 100 }, { "огурец", 100 }, { "яблоко", 150 }, { "банан", 120 },
            { "груша", 120 }, { "апельсин", 150 }, { "лимон", 100 }, { "чеснок", 5 },
            { "перец", 120 }, { "свекла", 150 }
        };
        private static readonly Dictionary<string, double> Tbsp = new Dictionary<string, double>
        {
            { "мука", 30 }, { "сахар", 25 }, { "масло сливочное", 20 },
            { "масло подсолнечное", 17 }, { "масло оливковое", 17 }, { "сметана", 25 },
            { "томатная паста", 30 }, { "мёд", 30 }, { "какао", 15 }, { "овсяные хлопья", 15 }
        };
        private static readonly Dictionary<string, double> Tsp = new Dictionary<string, double>
        {
            { "соль", 10 }, { "сахар", 8 }
        };
        private static readonly Dictionary<string, double> Cup = new Dictionary<string, double>
        {
            { "мука", 160 }, { "сахар", 200 }, { "рис", 200 }, { "гречка", 210 }, { "овсяные хлопья", 100 }
        };

        private static double Lookup(Dictionary<string, double> d, string canon, double def)
        {
            double v;
            return d.TryGetValue(canon, out v) ? v : def;
        }

        private static double ToGrams(string kind, double n, string canon)
        {
            switch (kind)
            {
                case "kg": return n * 1000.0;
                case "l": return n * 1000.0;
                case "ml": return n;
                case "pcs": return n * Lookup(Piece, canon, 100);
                case "tbsp": return n * Lookup(Tbsp, canon, 25);
                case "tsp": return n * Lookup(Tsp, canon, 8);
                case "cup": return n * Lookup(Cup, canon, 250);
                case "pinch": return n * 2.0;
                case "clove": return n * 5.0;
                case "bunch": return n * 20.0;
                case "packet": return n * 10.0;
                default: return n;
            }
        }
    }
}