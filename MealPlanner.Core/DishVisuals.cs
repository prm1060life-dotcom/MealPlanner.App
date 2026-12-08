using System.Collections.Generic;

namespace MealPlanner.Core
{
    public static class DishVisuals
    {
        private static readonly Dictionary<string, string> EmojiMap =
            new Dictionary<string, string>
        {
            { "каша", "🥣" }, { "овсян", "🥣" }, { "геркулес", "🥣" },
            { "омлет", "🍳" }, { "яичниц", "🍳" }, { "яйц", "🍳" },
            { "творог", "🥛" }, { "сырник", "🥞" }, { "запеканк", "🥧" },
            { "блин", "🥞" }, { "оладь", "🥞" },
            { "гречк", "🍲" }, { "рис", "🍚" }, { "плов", "🍚" },
            { "борщ", "🍜" }, { "суп", "🍜" }, { "рассольник", "🍜" },
            { "солянк", "🍜" }, { "харчо", "🍜" }, { "уха", "🍜" },
            { "рыб", "🐟" }, { "форель", "🐟" }, { "семг", "🐟" }, { "лосос", "🐟" },
            { "паста", "🍝" }, { "макарон", "🍝" }, { "спагетти", "🍝" },
            { "лазань", "🍝" }, { "болоньезе", "🍝" },
            { "чечевиц", "🥘" }, { "нут", "🥗" }, { "фасол", "🥘" },
            { "салат", "🥗" }, { "хумус", "🥗" },
            { "кури", "🍗" }, { "индейк", "🍗" },
            { "говядин", "🥩" }, { "свинин", "🥩" }, { "мясо", "🥩" },
            { "котлет", "🍖" }, { "тефтел", "🍖" }, { "фарш", "🍖" },
            { "драник", "🥔" }, { "картоф", "🥔" },
            { "пицц", "🍕" }, { "бутерброд", "🥪" }, { "сэндвич", "🥪" },
            { "шаурм", "🌯" }, { "бургер", "🍔" },
            { "овощ", "🥬" }, { "рагу", "🥘" }, { "голубц", "🥬" },
            { "гриб", "🍄" }, { "сыр", "🧀" }
        };

        public static string Emoji(string title)
        {
            if (string.IsNullOrEmpty(title)) return "🍽";
            string low = title.ToLower();
            foreach (var kv in EmojiMap)
                if (low.Contains(kv.Key)) return kv.Value;
            return "🍽";
        }

        // Цвет подложки под emoji (светлая / тёмная тема)
        public static string BgLight(string title)
        {
            string e = Emoji(title);
            switch (e)
            {
                case "🥣": case "🥞": case "🥧": return "#FFF3E5";
                case "🍳": case "🥛": case "🧀": return "#FFF9E0";
                case "🍲": case "🍜": case "🥘": return "#FFEDE5";
                case "🐟": return "#E8F1FF";
                case "🍝": case "🍕": return "#FFF0E8";
                case "🥗": case "🥬": case "🍄": return "#E8F7EE";
                case "🍗": case "🥩": case "🍖": return "#FFE8E8";
                case "🥔": return "#F5F0E8";
                default: return "#EEF2E9";
            }
        }

        public static string BgDark(string title)
        {
            string e = Emoji(title);
            switch (e)
            {
                case "🥣": case "🥞": case "🥧": return "#3A2A15";
                case "🍳": case "🥛": case "🧀": return "#332A10";
                case "🍲": case "🍜": case "🥘": return "#3A2015";
                case "🐟": return "#152438";
                case "🍝": case "🍕": return "#3A2418";
                case "🥗": case "🥬": case "🍄": return "#14301F";
                case "🍗": case "🥩": case "🍖": return "#3A1A1A";
                case "🥔": return "#2E2A20";
                default: return "#243029";
            }
        }
    }
}