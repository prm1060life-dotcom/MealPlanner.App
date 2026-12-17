using System;
using System.Collections.Generic;
using System.Linq;
using MealPlanner.Core;
using MealPlanner.Data;

namespace MealPlanner.Services
{
    public partial class ShoppingItem
    {
        public string Name { get; set; }
        public string Canonical { get; set; }
        public string Department { get; set; }
        public double TotalGrams { get; set; }
        public double HaveGrams { get; set; }
        public double BuyGrams { get; set; }
        public decimal EstimatedCost { get; set; }
        public string ProductName { get; set; }
        public int Packs { get; set; }
        public bool IsChecked { get; set; }
        public bool HasDiscount { get; set; }
        public bool FullyFromPantry { get { return BuyGrams <= 0.5; } }

        public string AmountText
        {
            get
            {
                double v = BuyGrams > 0 ? BuyGrams : TotalGrams;
                return v >= 1000 ? (v / 1000.0).ToString("0.##") + " кг" : v.ToString("F0") + " г";
            }
        }

        public string CostText
        {
            get
            {
                if (FullyFromPantry) return "✓ есть";
                return EstimatedCost > 0 ? EstimatedCost.ToString("F2") + " р." : "—";
            }
        }

        public string PacksText
        {
            get
            {
                if (FullyFromPantry) return "из моих продуктов";
                if (Packs <= 0) return "";
                string s = "×" + Packs + " уп.";
                if (HasDiscount) s += " 🏷";
                return s;
            }
        }

        public string ProductHint
        {
            get
            {
                if (FullyFromPantry)
                    return "Дома: " + (HaveGrams >= 1000
                        ? (HaveGrams / 1000.0).ToString("0.##") + " кг"
                        : HaveGrams.ToString("F0") + " г");
                if (HaveGrams > 0)
                    return "Дома " + HaveGrams.ToString("F0") + " г · " +
                           (string.IsNullOrEmpty(ProductName) ? "товар не найден" : ProductName);
                return string.IsNullOrEmpty(ProductName) ? "товар не найден" : ProductName;
            }
        }
    }

    public class ShoppingGroup : List<ShoppingItem>
    {
        public string Title { get; set; }
        public string Icon { get; set; }
        public decimal Subtotal { get; set; }

        public string Header
        {
            get { return Icon + "  " + Title + "  ·  " + Subtotal.ToString("F2") + " р."; }
        }

        public ShoppingGroup(string title, string icon, IEnumerable<ShoppingItem> items) : base(items)
        {
            Title = title;
            Icon = icon;
            decimal s = 0;
            foreach (var i in items) s += i.EstimatedCost;
            Subtotal = Math.Round(s, 2);
        }
    }

    public class ShoppingListBuilder
    {
        private readonly ProductCache _cache;

        private static readonly Dictionary<string, string[]> SearchWords =
            new Dictionary<string, string[]>
        {
            { "огурец", new[] { "огурц" } },
            { "помидор", new[] { "помидор", "томат" } },
            { "банан", new[] { "банан" } }, { "яйцо", new[] { "яйц" } },
            { "яблоко", new[] { "яблок" } }, { "картофель", new[] { "картоф" } },
            { "капуста", new[] { "капуст" } }, { "морковь", new[] { "морков" } },
            { "лук", new[] { "лук" } }, { "чеснок", new[] { "чеснок" } },
            { "свекла", new[] { "свекл" } }, { "грибы", new[] { "гриб", "шампиньон" } },
            { "овсяные хлопья", new[] { "овсян", "геркулес", "хлопья" } },
            { "куриное филе", new[] { "филе курин", "грудк", "куриц" } },
            { "говядина", new[] { "говядин" } }, { "свинина", new[] { "свинин" } },
            { "макаронные изделия", new[] { "макарон", "спагетти", "вермишель" } },
            { "растительное масло", new[] { "подсолнечн", "растительн" } },
            { "оливковое масло", new[] { "оливков" } }, { "сливочное масло", new[] { "сливочн" } },
            { "молоко", new[] { "молоко" } }, { "сметана", new[] { "сметан" } },
            { "творог", new[] { "творог" } }, { "сыр", new[] { "сыр" } },
            { "гречка", new[] { "греч" } }, { "рис", new[] { "рис" } },
            { "мука", new[] { "мука" } }, { "чечевица", new[] { "чечевиц" } },
            { "нут", new[] { "нут" } }, { "фасоль", new[] { "фасол" } },
            { "сахар", new[] { "сахар" } }, { "соль", new[] { "соль" } },
            { "перец", new[] { "перец" } }, { "рыба", new[] { "рыб", "филе" } },
            { "ягоды", new[] { "ягод", "смород", "малин", "черник", "клюкв" } },
            { "томатная паста", new[] { "томатн", "паста" } },
            { "овощная смесь", new[] { "смесь", "овощн" } },
            { "орехи", new[] { "орех" } }, { "мёд", new[] { "мед", "мёд" } },
            { "хлеб", new[] { "хлеб", "батон" } }
        };

        public ShoppingListBuilder(ProductCache cache)
        {
            _cache = cache;
        }

        public List<ShoppingItem> Build(List<DayPlan> plan)
        {
            return Build(plan, null, false);
        }

        public List<ShoppingItem> Build(List<DayPlan> plan, List<PantryItem> pantry, bool usePantry)
        {
            // ключ = канон + вид + сорт огурца
            var grams = new Dictionary<string, double>();
            var originals = new Dictionary<string, string>();
            if (plan == null) return new List<ShoppingItem>();

            foreach (var day in plan)
            {
                if (day == null || day.Meals == null) continue;
                foreach (var meal in day.Meals)
                {
                    if (meal == null || meal.Dishes == null) continue;
                    foreach (var dish in meal.Dishes)
                    {
                        if (dish == null || dish.Recipe == null || dish.Recipe.Ingredients == null) continue;
                        foreach (var ing in dish.Recipe.Ingredients)
                        {
                            if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                            string canon = IngredientNormalizer.Normalize(ing.ProductName);
                            if (canon.Length == 0) continue;
                            var kind = IngredientNormalizer.DetectKind(ing.ProductName);
                            var sort = canon == "огурец"
                                ? IngredientNormalizer.DetectCucumberSort(ing.ProductName)
                                : CucumberSort.Any;
                            string key = canon + "|" + (int)kind + "|" + (int)sort;

                            double amount = ing.AmountGrams * dish.Portion;
                            if (grams.ContainsKey(key)) grams[key] += amount;
                            else { grams[key] = amount; originals[key] = ing.ProductName; }
                        }
                    }
                }
            }

            var pantryDict = usePantry ? PantryHelper.ToDict(pantry) : new Dictionary<string, double>();
            var items = new List<ShoppingItem>();

            foreach (var kv in grams)
            {
                var parts = kv.Key.Split('|');
                string canon = parts[0];
                var kind = (ProductKind)int.Parse(parts[1]);
                var sort = (CucumberSort)int.Parse(parts[2]);

                double need = kv.Value;
                double have = 0;
                if (usePantry)
                {
                    double stored;
                    if (pantryDict.TryGetValue(canon, out stored)) have = Math.Min(stored, need);
                }
                double buy = need - have;

                var item = new ShoppingItem
                {
                    Name = IngredientNormalizer.DisplayName(originals[kv.Key]),
                    Canonical = canon,
                    Department = ShoppingDepartments.Get(canon),
                    TotalGrams = need,
                    HaveGrams = have,
                    BuyGrams = buy
                };

                if (buy > 0.5 && _cache != null)
                {
                    var found = FindBestProduct(canon, kind, sort, buy);
                    if (found != null)
                    {
                        item.ProductName = found.Item1.Name;
                        item.Packs = found.Item2;
                        item.EstimatedCost = found.Item3;
                        item.HasDiscount = found.Item1.HasDiscount;
                    }
                }
                items.Add(item);
            }

            return items
                .OrderBy(i => i.FullyFromPantry ? 1 : 0)
                .ThenBy(i => ShoppingDepartments.SortIndex(i.Department))
                .ThenBy(i => i.Name)
                .ToList();
        }

        public List<ShoppingGroup> BuildGroups(List<DayPlan> plan)
        {
            return BuildGroups(plan, null, false);
        }

        public List<ShoppingGroup> BuildGroups(List<DayPlan> plan, List<PantryItem> pantry, bool usePantry)
        {
            var items = Build(plan, pantry, usePantry);
            var groups = new List<ShoppingGroup>();
            var fromPantry = items.Where(i => i.FullyFromPantry).ToList();
            var toBuy = items.Where(i => !i.FullyFromPantry).ToList();

            foreach (var dep in ShoppingDepartments.Order)
            {
                var subset = toBuy.Where(i => i.Department == dep).ToList();
                if (subset.Count > 0)
                    groups.Add(new ShoppingGroup(dep, ShoppingDepartments.Icon(dep), subset));
            }
            if (fromPantry.Count > 0)
                groups.Add(new ShoppingGroup("Есть дома", "🏠", fromPantry));
            return groups;
        }

        private Tuple<CachedProduct, int, decimal> FindBestProduct(
    string canonical, ProductKind wantKind, CucumberSort wantSort, double neededGrams)
        {
            CachedProduct best = null;
            int bestPacks = 0;
            decimal bestCost = decimal.MaxValue;

            foreach (var p in _cache.GetAll())
            {
                if (p == null || string.IsNullOrEmpty(p.Name)) continue;
                if (p.KindEnum != wantKind) continue;

                // НОВАЯ ПРОВЕРКА со стоп-словами
                if (!ProductMatcher.Matches(p.Name, canonical)) continue;

                if (canonical == "огурец" && wantSort != CucumberSort.Any)
                {
                    var gotSort = IngredientNormalizer.DetectCucumberSort(p.Name);
                    if (gotSort != wantSort) continue;
                }

                double packGrams = p.WeightOrVolume > 0 ? p.WeightOrVolume * 1000.0 : 500.0;
                int packs = (int)Math.Ceiling(neededGrams / packGrams);
                if (packs < 1) packs = 1;
                decimal cost = packs * p.Price;

                if (cost < bestCost) { bestCost = cost; best = p; bestPacks = packs; }
            }

            if (best == null) return null;
            return Tuple.Create(best, bestPacks, Math.Round(bestCost, 2));
        }
    }
}