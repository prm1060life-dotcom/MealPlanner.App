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

        // === ПОИСК ЦЕНЫ ПРОДУКТА ===

        private CachedProduct FindProduct(string canonical)
        {
            if (_cache == null || string.IsNullOrEmpty(canonical)) return null;

            // 1. Прямое попадание по канону (самый быстрый путь)
            var direct = _cache.FindByCanonical(canonical);
            if (direct != null && !IsJunkProduct(direct.Name, canonical)) return direct;

            // 2. Получаем все товары
            var all = _cache.GetAll();
            if (all == null || all.Count == 0) return null;

            string canonLower = canonical.ToLower();
            CachedProduct best = null;
            double bestScore = double.MaxValue;

            foreach (var p in all)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.Name)) continue;

                // === ЖЁСТКИЙ ФИЛЬТР: сразу пропускаем мусор ===
                if (IsJunkProduct(p.Name, canonical)) continue;

                string nameLower = p.Name.ToLower();

                // === УМНЫЙ ПОИСК ===
                // Нам подходят только товары, которые:
                // А) Точно называются как ингредиент ("Морковь")
                // Б) Начинаются с ингредиента ("Морковь мытая", "Молоко 3.2%")
                // В) Содержат ингредиент как отдельное слово в начале ("Филе куриное")

                bool isMatch = false;

                // Точное совпадение
                if (nameLower == canonLower) isMatch = true;
                // Начинается с канона + пробел/цифра (Морковь мытая, Молоко 3.2%)
                else if (nameLower.StartsWith(canonLower + " ") || nameLower.StartsWith(canonLower + " 0123456789")) isMatch = true;
                // Для составных названий (куриное филе -> филе куриное)
                else if (canonLower.Contains(" "))
                {
                    // Если ищем "куриное филе", а товар "филе куриное" - это ок
                    if (nameLower == SwapWords(canonLower)) isMatch = true;
                }

                if (!isMatch) continue;

                double score = ScoreProduct(canonical, p);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }

            return best;
        }

        // Вспомогательный метод для перестановки слов (простой вариант)
        private string SwapWords(string s)
        {
            var parts = s.Split(' ');
            if (parts.Length == 2) return parts[1] + " " + parts[0];
            return s;
        }

        // === ФИЛЬТР МУСОРА ===
        private bool IsJunkProduct(string productName, string canonical)
        {
            if (string.IsNullOrWhiteSpace(productName)) return true;

            string name = productName.ToLower();
            string canon = canonical.ToLower();

            // 1. Детское питание и пюре (ГЛАВНАЯ ПРОБЛЕМА)
            // Если в названии есть "пюре", "детск", "агуша" и т.д. — это мусор
            // Исключение: если мы сами ищем "пюре" (редко, но бывает)
            if (!canon.Contains("пюре") && !canon.Contains("детск"))
            {
                string[] babyKeywords = {
                    "пюре", "детск", "малыш", "агуша", "фрутоняня",
                    "бабушкино лукошко", "маленькое счастье", "тема",
                    "педиашур", "нутрилон", "нан", "симилак", "хипп",
                    "гербер", "семпер", "бebi", "baby", "kids", "для детей"
                };
                foreach (var w in babyKeywords)
                    if (name.Contains(w)) return true;
            }

            // 2. Полуфабрикаты и готовые блюда
            string[] processedKeywords = {
                "ролтон", "доширак", "биг ланч", "горячий стакан",
                "фаршмак", "паштет", "паста", "соус", "кетчуп", "майонез",
                "приправ", "специи", "смесь для", "полуфабрикат",
                "замороженн", "консерв", "копчен", "вялен", "сушен", "маринован",
                "готовый", "быстрого приготовления", "лапша", "вермишель"
            };
            foreach (var w in processedKeywords)
                if (name.Contains(w)) return true;

            // 3. Напитки (если ищем не напиток)
            // Чтобы "лимон" не находил "чай с лимоном", а "яблоко" не находил "сок яблочный"
            if (!canon.Contains("чай") && !canon.Contains("кофе") && !canon.Contains("сок") && !canon.Contains("напиток"))
            {
                string[] drinkKeywords = { "чай", "кофе", "напиток", "нектар", "морс", "квас", "сок", "вода" };
                foreach (var w in drinkKeywords)
                {
                    // Если название содержит "сок", "чай" и т.д. — это напиток, а не продукт
                    if (name.Contains(w)) return true;
                }
            }

            // 4. Специфические исключения (хардкод для сложных случаев)
            switch (canon)
            {
                case "сахар":
                    // "Пюре без сахара" содержит слово "сахар", но это пюре.
                    // Фильтр пюре выше уже должен был его поймать, но на всякий случай:
                    if (name.Contains("пюре") || name.Contains("йогурт") || name.Contains("творог")) return true;
                    break;

                case "молоко":
                    // Исключаем растительное и сухое, если ищем обычное
                    if (name.Contains("кокос") || name.Contains("миндальн") || name.Contains("соевое") ||
                        name.Contains("сухое") || name.Contains("сгущен")) return true;
                    break;

                case "кефир":
                    // Исключаем детский
                    if (name.Contains("детск") || name.Contains("био") && name.Length > 15) return true;
                    break;
            }

            return false;
        }

        private double ScoreProduct(string canonical, CachedProduct p)
        {
            string name = p.Name.ToLower();
            string canonLower = canonical.ToLower();
            double score = 0;

            // Точное совпадение — идеально (0 баллов)
            if (name == canonLower) return 0;

            // Название начинается с канона — очень хорошо (10 баллов)
            if (name.StartsWith(canonLower)) score += 10;

            // Перестановка слов (филе куриное -> куриное филе) — хорошо (20 баллов)
            else if (name == SwapWords(canonLower)) score += 20;

            // Чем короче название, тем лучше (обычно простые продукты имеют короткие названия)
            // "Морковь" (7 букв) лучше чем "Морковь мытая экстра" (20 букв)
            score += (name.Length - canonLower.Length) * 0.5;

            // Предпочитаем адекватную цену за кг
            if (p.PricePerKg > 0)
            {
                if (p.PricePerKg > 100m) score += 50;      // слишком дорого для простого продукта
                else if (p.PricePerKg < 0.5m) score += 50;  // подозрительно дешево
            }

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