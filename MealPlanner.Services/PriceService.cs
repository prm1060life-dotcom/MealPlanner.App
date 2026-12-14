using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MealPlanner.Core;
using MealPlanner.Data;

namespace MealPlanner.Services
{
    public class PriceInfo
    {
        public decimal Cost { get; set; }
        public bool HasData { get; set; }
        public int MissingCount { get; set; }

        public string Text
        {
            get
            {
                if (!HasData) return "цены загружаются";
                if (Cost <= 0) return "— р.";
                string t = Cost.ToString("F2") + " р.";
                if (MissingCount > 0) t += " (~" + MissingCount + " без цены)";
                return t;
            }
        }

        public string ShortText
        {
            get
            {
                if (!HasData) return "…";
                return Cost > 0 ? Cost.ToString("F2") + " р." : "— р.";
            }
        }
    }

    public class PriceService
    {
        private readonly ProductCache _cache;
        private DateTime _lastAttempt = DateTime.MinValue;
        private const int RefreshIntervalHours = 12;

        public PriceService(ProductCache cache)
        {
            _cache = cache;
        }

        public bool HasPrices
        {
            get { return _cache != null && _cache.Count() > 0; }
        }

        public string StatusText
        {
            get
            {
                if (_cache == null || _cache.Count() == 0) return "Цены загружаются...";
                var last = _cache.LastUpdate();
                if (!last.HasValue) return "Цены загружаются...";
                return "Цены от " + RussianDates.TimeAgo(last.Value);
            }
        }

        public List<string> IngredientsOf(DayPlan day)
        {
            var set = new HashSet<string>();
            if (day == null || day.Meals == null) return new List<string>();

            foreach (var meal in day.Meals)
            {
                if (meal.Dishes == null) continue;
                foreach (var dish in meal.Dishes)
                {
                    if (dish.Recipe == null || dish.Recipe.Ingredients == null) continue;
                    foreach (var ing in dish.Recipe.Ingredients)
                    {
                        if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                        string canon = IngredientNormalizer.Normalize(ing.ProductName);
                        if (!string.IsNullOrEmpty(canon)) set.Add(canon);
                    }
                }
            }
            return set.ToList();
        }

        public List<string> IngredientsOf(List<DayPlan> plan, int days)
        {
            var set = new HashSet<string>();
            if (plan == null) return new List<string>();

            int count = Math.Min(days, plan.Count);
            for (int i = 0; i < count; i++)
            {
                var day = plan[i];
                if (day == null || day.Meals == null) continue;
                foreach (var meal in day.Meals)
                {
                    if (meal.Dishes == null) continue;
                    foreach (var dish in meal.Dishes)
                    {
                        if (dish.Recipe == null || dish.Recipe.Ingredients == null) continue;
                        foreach (var ing in dish.Recipe.Ingredients)
                        {
                            if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                            string canon = IngredientNormalizer.Normalize(ing.ProductName);
                            if (!string.IsNullOrEmpty(canon)) set.Add(canon);
                        }
                    }
                }
            }
            return set.ToList();
        }

        public async Task<bool> AutoRefreshAsync(List<string> ingredients, IProgress<string> progress)
        {
            if (ingredients == null || ingredients.Count == 0) return false;

            var last = _cache != null ? _cache.LastUpdate() : null;
            bool stale = !last.HasValue ||
                         (DateTime.Now - last.Value).TotalHours >= RefreshIntervalHours;

            bool missing = false;
            foreach (var ing in ingredients)
            {
                if (_cache == null || !_cache.HasProduct(ing)) { missing = true; break; }
            }

            if (!stale && !missing) return false;

            if ((DateTime.Now - _lastAttempt).TotalMinutes < 5 && !missing) return false;

            return await RefreshPricesFor(ingredients, progress);
        }

        public async Task ForceRefreshAsync(List<string> ingredients, IProgress<string> progress)
        {
            if (ingredients == null || ingredients.Count == 0) return;
            await RefreshPricesFor(ingredients, progress);
        }

        private async Task<bool> RefreshPricesFor(List<string> ingredients, IProgress<string> progress)
        {
            _lastAttempt = DateTime.Now;
            try
            {
                if (progress != null) progress.Report("Цены из локальной базы...");

                if (_cache != null && _cache.Count() > 0)
                {
                    if (progress != null) progress.Report("Товаров в базе: " + _cache.Count());
                    return true;
                }

                if (progress != null) progress.Report(StatusText);
                return false;
            }
            catch
            {
                if (progress != null) progress.Report(AppTexts.ErrPrices);
                return false;
            }
        }

        private List<string> MapToCategories(List<string> ingredients)
        {
            var cats = new HashSet<string>();
            foreach (var ing in ingredients)
            {
                string c = CategoryFor(ing);
                if (!string.IsNullOrEmpty(c)) cats.Add(c);
            }

            if (cats.Count == 0)
            {
                cats.Add("ovoshchi-frukty");
                cats.Add("molochnye-produkty");
                cats.Add("myaso-ptica");
                cats.Add("krupy-makarony");
            }
            return cats.ToList();
        }

        private string CategoryFor(string canonical)
        {
            if (string.IsNullOrEmpty(canonical)) return "";

            switch (canonical)
            {
                case "молоко":
                case "творог":
                case "сметана":
                case "сыр":
                case "кефир":
                case "йогурт":
                case "сливки":
                case "масло сливочное":
                case "сгущенное молоко":
                    return "molochnye-produkty";

                case "куриное филе":
                case "индейка":
                case "говядина":
                case "свинина":
                case "баранина":
                case "фарш":
                case "печень":
                    return "myaso-ptica";

                case "рыба":
                case "креветки":
                case "кальмар":
                    return "ryba-moreprodukty";

                case "гречка":
                case "рис":
                case "овсяные хлопья":
                case "макароны":
                case "мука":
                case "чечевица":
                case "нут":
                case "фасоль":
                case "горох":
                    return "krupy-makarony";

                case "картофель":
                case "морковь":
                case "лук":
                case "чеснок":
                case "капуста":
                case "свекла":
                case "огурец":
                case "помидор":
                case "перец":
                case "тыква":
                case "грибы":
                case "овощная смесь":
                case "зелень":
                    return "ovoshchi-frukty";

                case "яблоко":
                case "банан":
                case "груша":
                case "апельсин":
                case "лимон":
                case "ягоды":
                    return "ovoshchi-frukty";

                case "яйца":
                    return "yayca";

                case "масло подсолнечное":
                case "масло оливковое":
                case "сахар":
                case "соль":
                case "томатная паста":
                case "кетчуп":
                    return "bakaleya";

                case "хлеб":
                    return "hleb-vypechka";

                case "орехи":
                case "арахис":
                case "изюм":
                case "мёд":
                case "шоколад":
                case "какао":
                    return "sladosti-sneki";

                default:
                    return "bakaleya";
            }
        }

        private CachedProduct FindProduct(string canonical)
        {
            if (_cache == null || string.IsNullOrEmpty(canonical)) return null;

            // 1. Прямое попадание по канону
            var direct = _cache.FindByCanonical(canonical);
            if (direct != null && !IsJunkProduct(direct.Name, canonical)) return direct;

            // 2. Получаем все товары и фильтруем
            var all = _cache.GetAll();
            if (all == null || all.Count == 0) return null;

            var terms = IngredientNormalizer.GetSearchTerms(canonical);
            CachedProduct best = null;
            double bestScore = double.MaxValue;

            foreach (var p in all)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.Name)) continue;

                // === ЖЁСТКИЙ ФИЛЬТР: пропускаем мусор ===
                if (IsJunkProduct(p.Name, canonical)) continue;

                bool matches = false;
                foreach (var term in terms)
                {
                    if (IngredientNormalizer.MatchesQuery(term, p.Name))
                    {
                        matches = true;
                        break;
                    }
                }
                if (!matches) continue;

                double score = ScoreProduct(canonical, p);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }

            return best;
        }

        // === НОВЫЙ МЕТОД: проверка на мусорные товары ===
        private bool IsJunkProduct(string productName, string canonical)
        {
            if (string.IsNullOrWhiteSpace(productName)) return true;

            string name = productName.ToLower();
            string canon = canonical.ToLower();

            // Если название слишком длинное относительно канона — скорее всего составной продукт
            if (name.Length > canon.Length + 25) return true;

            // === ЧЁРНЫЙ СПИСОК СЛОВ ===
            // Детское питание
            string[] babyFood = {
        "пюре", "детск", "малыш", "агуша", "фрутоняня",
        "бабушкино лукошко", "маленькое счастье", "тема",
        "педиашур", "нутрилон", "нан", "симилак", "хипп",
        "гербер", "семпер", "бebi", "baby", "kids"
    };
            foreach (var w in babyFood)
                if (name.Contains(w)) return true;

            // Полуфабрикаты и готовые блюда
            string[] processed = {
        "ролтон", "доширак", "биг ланч", "горячий стакан",
        "фаршмак", "паштет", "паста", "соус", "кетчуп", "майонез",
        "приправ", "специи", "смесь для", "полуфабрикат",
        "замороженн", "консерв", "копчен", "вялен", "сушен", "маринован",
        "готовый", "быстрого приготовления"
    };
            foreach (var w in processed)
                if (name.Contains(w)) return true;

            // Напитки (если ищем не напиток)
            if (canon != "чай" && canon != "кофе" && canon != "сок")
            {
                string[] drinks = { "чай", "кофе", "напиток", "нектар", "морс", "квас" };
                foreach (var w in drinks)
                    if (name.Contains(w)) return true;
            }

            // Специфические исключения для конкретных продуктов
            switch (canon)
            {
                case "капуста":
                    if (name.Contains("цветн") && name.Contains("пюре")) return true;
                    break;
                case "морковь":
                    if (name.Contains("пюре")) return true;
                    break;
                case "лимон":
                    if (name.Contains("чай") || name.Contains("напиток")) return true;
                    break;
                case "яблоко":
                    if (name.Contains("пюре") || name.Contains("сок") || name.Contains("чипсы")) return true;
                    break;
                case "ягоды":
                    if (name.Contains("пюре") || name.Contains("варенье") || name.Contains("джем")) return true;
                    break;
                case "кефир":
                    if (name.Contains("детск") || name.Contains("био") && name.Contains("дет")) return true;
                    break;
                case "молоко":
                    if (name.Contains("детск") || name.Contains("сгущен") || name.Contains("кокос") || name.Contains("миндальн")) return true;
                    break;
                case "творог":
                    if (name.Contains("пюре") || name.Contains("сырок") && name.Contains("глазир")) return true;
                    break;
                case "говядина":
                    if (name.Contains("лапш") || name.Contains("ролтон") || name.Contains("тушенка")) return true;
                    break;
                case "куриное филе":
                case "филе куриное":
                    if (name.Contains("приправ") || name.Contains("специи") || name.Contains("бульон")) return true;
                    break;
                case "рыба":
                    if (name.Contains("паст") || name.Contains("паштет") || name.Contains("консерв")) return true;
                    break;
                case "фарш":
                    if (name.Contains("фаршмак") || name.Contains("паштет")) return true;
                    break;
            }

            return false;
        }

        private double ScoreProduct(string canonical, CachedProduct p)
        {
            string name = p.Name.ToLower();
            string canonLower = canonical.ToLower();
            double score = 0;

            // Точное совпадение — идеально
            if (name == canonLower) score -= 1000;
            // Название начинается с канона — очень хорошо
            else if (name.StartsWith(canonLower + " ")) score -= 500;
            else if (name.StartsWith(canonLower)) score -= 400;
            // Канон отдельным словом
            else if (name.Contains(" " + canonLower + " ")) score -= 300;
            else if (name.EndsWith(" " + canonLower)) score -= 250;
            // Просто содержит — слабее
            else if (name.Contains(canonLower)) score -= 100;

            // === ШТРАФЫ ЗА НЕРелевантные ТОВАРЫ ===

            // Детское питание / пюре — высокий штраф
            string[] babyFood = { "пюре", "детск", "малыш", "агуша", "фрутоняня",
                          "бабушкино лукошко", "маленькое счастье" };
            foreach (var w in babyFood)
                if (name.Contains(w)) score += 500;

            // Готовые блюда / полуфабрикаты
            string[] processed = { "готов", "полуфабрикат", "замороженн", "консерв",
                           "копчен", "вялен", "сушен", "маринован", "кетчуп",
                           "соус", "майонез", "приправа" };
            foreach (var w in processed)
                if (name.Contains(w)) score += 200;

            // Составные продукты (содержат "из", "с", "и" — вероятно смесь)
            if (name.Contains(" из ") || name.Contains(" с ") && name.Length > canonLower.Length + 10)
                score += 150;

            // Штраф за длинное название (простые продукты имеют короткие названия)
            score += Math.Max(0, name.Length - canonLower.Length) * 2;

            // Предпочитаем адекватную цену за кг
            if (p.PricePerKg > 0)
            {
                if (p.PricePerKg > 100m) score += 100;      // слишком дорого
                else if (p.PricePerKg < 0.5m) score += 100;  // подозрительно дешево
            }

            // Бонус за короткое название (ближе к простому продукту)
            if (name.Length <= canonLower.Length + 5) score -= 50;

            return score;
        }

        private decimal IngredientCost(string productName, double grams, out bool found)
        {
            found = false;
            if (string.IsNullOrWhiteSpace(productName) || grams <= 0) return 0;

            string canon = IngredientNormalizer.Normalize(productName);
            var product = FindProduct(canon);
            if (product == null) return 0;

            found = true;
            decimal effectivePerKg = product.EffectivePricePerKg;
            if (effectivePerKg <= 0) effectivePerKg = product.PricePerKg;

            decimal cost = (decimal)(grams / 1000.0) * effectivePerKg;
            return Math.Round(cost, 4);
        }

        public PriceInfo DishPrice(MealDish dish)
        {
            var info = new PriceInfo();
            if (dish == null || dish.Recipe == null) return info;
            if (_cache == null || _cache.Count() == 0) return info;

            info.HasData = true;
            decimal total = 0;
            int missing = 0;

            if (dish.Recipe.Ingredients != null)
            {
                foreach (var ing in dish.Recipe.Ingredients)
                {
                    if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                    if (ing.IsOptional) continue;

                    double grams = ing.AmountGrams * dish.Portion;
                    bool found;
                    decimal c = IngredientCost(ing.ProductName, grams, out found);
                    if (found) total += c;
                    else missing++;
                }
            }

            info.Cost = Math.Round(total, 2);
            info.MissingCount = missing;
            return info;
        }

        public PriceInfo MealPrice(PlannedMeal meal)
        {
            var info = new PriceInfo();
            if (meal == null || meal.Dishes == null) return info;
            if (_cache == null || _cache.Count() == 0) return info;

            info.HasData = true;
            decimal total = 0;
            int missing = 0;

            foreach (var dish in meal.Dishes)
            {
                var dp = DishPrice(dish);
                total += dp.Cost;
                missing += dp.MissingCount;
            }

            info.Cost = Math.Round(total, 2);
            info.MissingCount = missing;
            return info;
        }

        public PriceInfo DayPrice(DayPlan day)
        {
            var info = new PriceInfo();
            if (day == null || day.Meals == null) return info;
            if (_cache == null || _cache.Count() == 0) return info;

            info.HasData = true;
            decimal total = 0;
            int missing = 0;

            foreach (var meal in day.Meals)
            {
                var mp = MealPrice(meal);
                total += mp.Cost;
                missing += mp.MissingCount;
            }

            info.Cost = Math.Round(total, 2);
            info.MissingCount = missing;
            return info;
        }

        public PriceInfo RangePrice(List<DayPlan> plan, int days)
        {
            var info = new PriceInfo();
            if (plan == null || plan.Count == 0) return info;
            if (_cache == null || _cache.Count() == 0) return info;

            info.HasData = true;
            decimal total = 0;
            int missing = 0;
            int count = Math.Min(days, plan.Count);

            for (int i = 0; i < count; i++)
            {
                var dp = DayPrice(plan[i]);
                total += dp.Cost;
                missing += dp.MissingCount;
            }

            if (count > 0 && count < days)
            {
                decimal perDay = total / count;
                total = Math.Round(perDay * days, 2);
                missing = (int)Math.Round((double)missing / count * days);
            }

            info.Cost = Math.Round(total, 2);
            info.MissingCount = missing;
            return info;
        }

        public List<string> DishPriceDetails(MealDish dish)
        {
            var lines = new List<string>();
            if (dish == null || dish.Recipe == null || dish.Recipe.Ingredients == null)
                return lines;

            foreach (var ing in dish.Recipe.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;

                double grams = ing.AmountGrams * dish.Portion;
                string canon = IngredientNormalizer.Normalize(ing.ProductName);
                var product = FindProduct(canon);

                string name = IngredientNormalizer.DisplayName(ing.ProductName);
                string amount = grams >= 1000
                    ? (grams / 1000).ToString("F2") + " кг"
                    : grams.ToString("F0") + " г";

                if (product != null)
                {
                    bool found;
                    decimal cost = IngredientCost(ing.ProductName, grams, out found);
                    lines.Add("• " + name + " " + amount + " — " + cost.ToString("F2") + " р.");
                    lines.Add("   " + product.Name + " · " +
                            product.EffectivePricePerKg.ToString("F2") + " р/кг" +
                            (product.HasDiscount ? " 🔥 скидка" : ""));
                }
                else
                {
                    lines.Add("• " + name + " " + amount + " — цена не найдена");
                }
            }

            return lines;
        }

        public List<string> MissingIngredients(List<DayPlan> plan, int days)
        {
            var missing = new List<string>();
            var ings = IngredientsOf(plan, days);
            foreach (var ing in ings)
            {
                if (FindProduct(ing) == null)
                    missing.Add(IngredientNormalizer.DisplayName(ing));
            }
            return missing;
        }
    }
}