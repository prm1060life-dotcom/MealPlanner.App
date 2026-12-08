using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MealPlanner.Core;
using MealPlanner.Data;

namespace MealPlanner.Services
{
    // Результат расчёта стоимости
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
        private readonly EdostavkaApiClient _api;
        private DateTime _lastAttempt = DateTime.MinValue;
        private const int RefreshIntervalHours = 12;

        public PriceService(ProductCache cache)
        {
            _cache = cache;
            _api = new EdostavkaApiClient();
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

        // === СБОР ИНГРЕДИЕНТОВ ===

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

        // === ОБНОВЛЕНИЕ ЦЕН ===

        public async Task<bool> AutoRefreshAsync(List<string> ingredients, IProgress<string> progress)
        {
            if (ingredients == null || ingredients.Count == 0) return false;

            // Проверяем нужно ли обновление
            var last = _cache != null ? _cache.LastUpdate() : null;
            bool stale = !last.HasValue ||
                         (DateTime.Now - last.Value).TotalHours >= RefreshIntervalHours;

            // Есть ли недостающие ингредиенты
            bool missing = false;
            foreach (var ing in ingredients)
            {
                if (_cache == null || !_cache.HasProduct(ing)) { missing = true; break; }
            }

            if (!stale && !missing) return false;

            // Не чаще раза в 5 минут при неудачах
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
                if (progress != null) progress.Report("Загружаю цены продуктов...");

                var categories = MapToCategories(ingredients);
                int total = 0;
                int done = 0;

                foreach (var cat in categories)
                {
                    done++;
                    if (progress != null)
                        progress.Report("Обновляю цены: " + done + "/" + categories.Count + " · " + total + " товаров");

                    try
                    {
                        var products = await _api.GetProductsAsync(cat);
                        if (products != null && products.Count > 0)
                        {
                            if (_cache != null) _cache.SaveProducts(products);
                            total += products.Count;
                        }
                    }
                    catch { /* одна категория упала — идём дальше */ }

                    await Task.Delay(300);   // не долбим сервер
                }

                if (total > 0)
                {
                    if (progress != null) progress.Report("Цены обновлены: " + total + " товаров");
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

        // Какие категории запрашивать под наши ингредиенты
        private List<string> MapToCategories(List<string> ingredients)
        {
            var cats = new HashSet<string>();
            foreach (var ing in ingredients)
            {
                string c = CategoryFor(ing);
                if (!string.IsNullOrEmpty(c)) cats.Add(c);
            }

            // Базовый набор если ничего не определилось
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

        // === ПОИСК ЦЕНЫ ПРОДУКТА ===

        // Найти лучший товар под ингредиент с защитой от ложных совпадений
        private CachedProduct FindProduct(string canonical)
        {
            if (_cache == null || string.IsNullOrEmpty(canonical)) return null;

            // 1. Прямое попадание по канону
            var direct = _cache.FindByCanonical(canonical);
            if (direct != null) return direct;

            // 2. Получаем все товары и фильтруем через MatchesQuery
            var all = _cache.GetAll();
            if (all == null || all.Count == 0) return null;

            var terms = IngredientNormalizer.GetSearchTerms(canonical);
            CachedProduct best = null;
            double bestScore = double.MaxValue;

            foreach (var p in all)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.Name)) continue;

                // ГЛАВНОЕ: строгая проверка соответствия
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

                // Оценка: чем ближе название к канону и чем дешевле — тем лучше
                double score = ScoreProduct(canonical, p);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }

            return best;
        }

        private double ScoreProduct(string canonical, CachedProduct p)
        {
            string name = p.Name.ToLower();
            double score = 0;

            // Точное совпадение — идеально
            if (name == canonical) score -= 100;
            // Начинается с канона — очень хорошо
            else if (name.StartsWith(canonical)) score -= 60;
            // Канон отдельным словом — хорошо
            else if (name.Contains(" " + canonical + " ") || name.EndsWith(" " + canonical))
                score -= 40;
            // Просто содержит — приемлемо
            else if (name.Contains(canonical)) score -= 20;

            // Штраф за длинное название (обычно это составной продукт)
            score += name.Length * 0.3;

            // Штраф за слова-признаки переработки
            string[] processed = { "готов", "полуфабрикат", "замороженн", "консерв",
                                   "копчен", "вялен", "сушен", "маринован" };
            foreach (var w in processed)
                if (name.Contains(w)) score += 15;

            // Предпочитаем адекватную цену за кг (не деликатесы)
            if (p.PricePerKg > 0)
            {
                if (p.PricePerKg > 60) score += 25;      // дорого — вероятно не то
                else if (p.PricePerKg < 1) score += 30;  // подозрительно дешево
            }

            return score;
        }

        // Цена ингредиента за нужное количество грамм
        private decimal IngredientCost(string productName, double grams, out bool found)
        {
            found = false;
            if (string.IsNullOrWhiteSpace(productName) || grams <= 0) return 0;

            string canon = IngredientNormalizer.Normalize(productName);
            var product = FindProduct(canon);
            if (product == null) return 0;

            found = true;
            // Используем цену СО СКИДКОЙ если есть
            decimal effectivePerKg = product.EffectivePricePerKg;
            if (effectivePerKg <= 0) effectivePerKg = product.PricePerKg;

            decimal cost = (decimal)(grams / 1000.0) * effectivePerKg;
            return Math.Round(cost, 4);
        }

        // === РАСЧЁТ СТОИМОСТИ ===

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

            // Если дней меньше запрошенного — экстраполируем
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

        // Детализация по ингредиентам блюда — для диалога стоимости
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

        // Диагностика: какие ингредиенты без цен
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