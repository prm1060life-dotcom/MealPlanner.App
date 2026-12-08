namespace MealPlanner.Core
{
    // Способ обработки / состояние продукта
    public enum ProductKind
    {
        Fresh = 0,      // свежий
        Pickled = 1,    // маринованный / солёный
        Frozen = 2,     // замороженный
        Dried = 3,      // сушёный
        Canned = 4,     // консервированный
        Smoked = 5,     // копчёный
        Cooked = 6      // готовый к употреблению
    }

    // Сорт огурцов — влияет на цену и применение
    public enum CucumberSort
    {
        Any = 0,        // любой
        Smooth = 1,     // гладкий (салатный)
        Prickly = 2     // колючий (для засолки)
    }

    public static class ProductKindHelper
    {
        public static string Title(ProductKind kind)
        {
            switch (kind)
            {
                case ProductKind.Fresh: return "Свежий";
                case ProductKind.Pickled: return "Маринованный";
                case ProductKind.Frozen: return "Замороженный";
                case ProductKind.Dried: return "Сушёный";
                case ProductKind.Canned: return "Консервированный";
                case ProductKind.Smoked: return "Копчёный";
                case ProductKind.Cooked: return "Готовый";
                default: return "Свежий";
            }
        }

        public static string Icon(ProductKind kind)
        {
            switch (kind)
            {
                case ProductKind.Fresh: return "🥬";
                case ProductKind.Pickled: return "🥒";
                case ProductKind.Frozen: return "🧊";
                case ProductKind.Dried: return "🍂";
                case ProductKind.Canned: return "🥫";
                case ProductKind.Smoked: return "🔥";
                case ProductKind.Cooked: return "🍲";
                default: return "🥬";
            }
        }

        // Определяем обработку по названию товара
        public static ProductKind Detect(string productName)
        {
            if (string.IsNullOrWhiteSpace(productName)) return ProductKind.Fresh;
            string low = productName.ToLower();

            if (Contains(low, "маринован", "солён", "солен", "квашен", "консервированн огур",
                            "корнишон", "в рассоле", "малосольн"))
                return ProductKind.Pickled;

            if (Contains(low, "заморожен", "свежеморожен", "шоковой заморозки", "frozen"))
                return ProductKind.Frozen;

            if (Contains(low, "сушен", "сушён", "вялен", "изюм", "курага", "чернослив",
                            "сухофрукт", "dried"))
                return ProductKind.Dried;

            if (Contains(low, "копчен", "копчён", "холодного копчения", "горячего копчения",
                            "smoked"))
                return ProductKind.Smoked;

            if (Contains(low, "консерв", "в собственном соку", "в масле", "пресерв",
                            "тушенк", "тушёнк", "canned"))
                return ProductKind.Canned;

            if (Contains(low, "готов", "отварн", "запечен", "жарен", "варен", "варён"))
                return ProductKind.Cooked;

            return ProductKind.Fresh;
        }

        private static bool Contains(string text, params string[] words)
        {
            foreach (var w in words)
                if (text.Contains(w)) return true;
            return false;
        }

        // Совместимы ли обработки для замены в рецепте
        public static bool Compatible(ProductKind wanted, ProductKind actual)
        {
            if (wanted == actual) return true;

            // Свежий можно заменить замороженным
            if (wanted == ProductKind.Fresh && actual == ProductKind.Frozen) return true;
            if (wanted == ProductKind.Frozen && actual == ProductKind.Fresh) return true;

            // Остальные замены нежелательны: солёный огурец ≠ свежий
            return false;
        }

        // Коэффициент пересчёта веса при замене обработки
        public static double WeightFactor(ProductKind from, ProductKind to)
        {
            // Сушёные продукты легче в 4-5 раз
            if (from == ProductKind.Fresh && to == ProductKind.Dried) return 0.2;
            if (from == ProductKind.Dried && to == ProductKind.Fresh) return 5.0;

            // Замороженные теряют влагу при разморозке
            if (from == ProductKind.Fresh && to == ProductKind.Frozen) return 1.0;

            return 1.0;
        }
    }

    public static class CucumberSortHelper
    {
        public static string Title(CucumberSort sort)
        {
            switch (sort)
            {
                case CucumberSort.Smooth: return "Гладкий";
                case CucumberSort.Prickly: return "Колючий";
                default: return "Любой";
            }
        }

        public static CucumberSort Detect(string productName)
        {
            if (string.IsNullOrWhiteSpace(productName)) return CucumberSort.Any;
            string low = productName.ToLower();

            if (low.Contains("гладк") || low.Contains("салатн") || low.Contains("длинноплод") ||
                low.Contains("тепличн") || low.Contains("грунтов гладк"))
                return CucumberSort.Smooth;

            if (low.Contains("колюч") || low.Contains("пупырчат") || low.Contains("засолочн") ||
                low.Contains("короткоплод") || low.Contains("для засолки"))
                return CucumberSort.Prickly;

            return CucumberSort.Any;
        }

        public static bool Matches(CucumberSort wanted, CucumberSort actual)
        {
            if (wanted == CucumberSort.Any) return true;
            if (actual == CucumberSort.Any) return true;
            return wanted == actual;
        }
    }
}