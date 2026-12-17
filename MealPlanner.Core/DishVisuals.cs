using System.Collections.Generic;

namespace MealPlanner.Core
{
    public static class DishVisuals
    {
        private static readonly Dictionary<string, string> EmojiMap =
            new Dictionary<string, string>
        {
            { "компот", "🥤" }, { "морс", "🥤" }, { "кисель", "🥤" },
            { "каша ", "🥣 " }, { "овсян ", "🥣 " }, { "геркулес ", "🥣 " },
            { "омлет ", "🍳 " }, { "яичниц ", "🍳 " }, { "яйц ", "🍳 " },
            { "творог ", "🥛 " }, { "сырник ", "🥞 " }, { "запеканк ", "🥧 " },
            { "блин ", "🥞 " }, { "оладь ", "🥞 " },
            { "гречк ", "🍲 " }, { "рис ", "🍚 " }, { "плов ", "🍚 " },
            { "борщ ", "🍜 " }, { "суп ", "🍜 " }, { "рассольник ", "🍜 " },
            { "солянк ", "🍜 " }, { "харчо ", "🍜 " }, { "уха ", "🍜 " },
            { "рыб ", "🐟 " }, { "форель ", "🐟 " }, { "семг ", "🐟 " }, { "лосос ", "🐟 " },
            { "паста ", "🍝 " }, { "макарон ", "🍝 " }, { "спагетти ", "🍝 " },
            { "лазань ", "🍝 " }, { "болоньезе ", "🍝 " },
            { "чечевиц ", "🥘 " }, { "нут ", "🥗 " }, { "фасол ", "🥘 " },
            { "салат ", "🥗 " }, { "хумус ", "🥗 " },
            { "кури ", "🍗 " }, { "индейк ", "🍗 " },
            { "говядин ", "🥩 " }, { "свинин ", "🥩 " }, { "мясо ", "🥩 " },
            { "котлет ", "🍖 " }, { "тефтел ", "🍖 " }, { "фарш ", "🍖 " },
            { "драник ", "🥔 " }, { "картоф ", "🥔 " },
            { "пицц ", "🍕 " }, { "бутерброд ", "🥪 " }, { "сэндвич ", "🥪 " },
            { "шаурм ", "🌯 " }, { "бургер ", "🍔 " },
            { "овощ ", "🥬 " }, { "рагу ", "🥘 " }, { "голубц ", "🥬 " },
            { "гриб ", "🍄 " }, { "сыр ", "🧀 " },
            { "чай", "☕" }, { "кофе", "☕" }, { "какао", "☕" },
            { "сок", "🧃" }, { "напиток", "🥤" }
        };

        public static string Emoji(string title)
        {
            if (string.IsNullOrEmpty(title)) return "🍽";
            string low = title.ToLower();
            foreach (var kv in EmojiMap)
                if (low.Contains(kv.Key)) return kv.Value;
            return "🍽";
        }

        // Локальная иконка по типу блюда. "" = напиток/неизвестное → emoji-плитка.
        public static string Icon(string title)
        {
            string t = string.IsNullOrEmpty(title) ? "" : title.ToLower();

            // Неоднозначные напитки — сразу (кисель овсяный ≠ каша)
            if (t.Contains("компот") || t.Contains("морс") || t.Contains("кисель")) return "food_drink.png";

            if (t.Contains("запеканк")) return "food_casserole.png";
            // Каша ПЕРЕД творогом: "Каша с творогом" — это каша
            if (t.Contains("каша") || t.Contains("овсян") || t.Contains("геркулес") ||
                t.Contains("манная") || t.Contains("пшенн")) return "food_porridge.png";
            if (t.Contains("сырник") || t.Contains("творог") || t.Contains("творожн")) return "food_curd.png";
            if (t.Contains("омлет") || t.Contains("яичниц") || t.Contains("яйц") || t.Contains("фриттат")) return "food_eggs.png";
            if (t.Contains("суп") || t.Contains("борщ") || t.Contains("рассольник") ||
                t.Contains("солянк") || t.Contains("харчо") || t.Contains("уха") ||
                t.Contains("бульон") || t.StartsWith("щи ") || t.Contains(" щи ")) return "food_soup.png";
            if (t.Contains("оладь") || t.Contains("блин") || t.Contains("панкейк") ||
                t.Contains("драник") || t.Contains("печенье") || t.Contains("кекс") ||
                t.Contains("пирог") || t.Contains("пицц")) return "food_bakery.png";
            if (t.Contains("макарон") || t.Contains("спагетти") || t.Contains("паста") ||
                t.Contains("лапша") || t.Contains("вермишель") || t.Contains("пенне") ||
                t.Contains("фузилли") || t.Contains("лазань") || t.Contains("болоньезе")) return "food_pasta.png";
            if (t.Contains("салат") || t.Contains("винегрет") || t.Contains("хумус")) return "food_salad.png";

            // Овощные/крупяные котлеты без мяса — не мясо
            bool hasMeatWord = t.Contains("кури") || t.Contains("курин") || t.Contains("индейк") ||
                t.Contains("говядин") || t.Contains("говяж") || t.Contains("свинин") ||
                t.Contains("баранин") || t.Contains("мяс") || t.Contains("цыплен") || t.Contains("печень");
            bool isCutlet = t.Contains("котлет") || t.Contains("тефтел") || t.Contains("фарш") || t.Contains("биточк");
            bool hasVeg = t.Contains("свекл") || t.Contains("свекольн") || t.Contains("морков") ||
                t.Contains("капуст") || t.Contains("кабачк") || t.Contains("картоф") || t.Contains("тыкв") ||
                t.Contains("гриб") || t.Contains("овощ") || t.Contains("чечевиц") || t.Contains("фасол") ||
                t.Contains("нут") || t.Contains("рис") || t.Contains("греч") || t.Contains("пшен");
            if (isCutlet && !hasMeatWord && hasVeg) return "food_veg.png";

            if (t.Contains("рыб") || t.Contains("лосос") || t.Contains("семг") || t.Contains("форел") ||
                t.Contains("треск") || t.Contains("минтай") || t.Contains("хек") || t.Contains("скумбр") ||
                t.Contains("сельд") || t.Contains("креветк") || t.Contains("кальмар") || t.Contains("тунец") ||
                t.Contains("горбуш") || t.Contains("кета") || t.Contains("судак") || t.Contains("окунь") ||
                t.Contains("камбала") || t.Contains("тилапи") || t.Contains("сайр") || t.Contains("ставрид")) return "food_fish.png";
            if (hasMeatWord || isCutlet || t.Contains("бедр") || t.Contains("грудк") ||
                t.Contains("крыл") || t.Contains("окороч") || t.Contains("бургер") || t.Contains("шаурм")) return "food_meat.png";
            if (t.Contains("рагу") || t.Contains("овощ") || t.Contains("кабачк") || t.Contains("баклажан") ||
                t.Contains("брокколи") || t.Contains("цветн") || t.Contains("тыкв") || t.Contains("гриб") ||
                t.Contains("голубц") || t.Contains("картоф") || t.Contains("капуст") || t.Contains("морков") ||
                t.Contains("свекл") || t.Contains("перец")) return "food_veg.png";
            if (t.Contains("греч") || t.Contains("рис") || t.Contains("плов") || t.Contains("гарнир") ||
                t.Contains("перлов") || t.Contains("булгур") || t.Contains("кускус") ||
                t.Contains("чечевиц") || t.Contains("фасол") || t.Contains("горох") || t.Contains("нут")) return "food_garnish.png";

            // Напитки — в конце, чтобы "Сырники с какао" остались творогом
            if (t.Contains("чай") || t.Contains("кофе") || t.Contains("какао") ||
                t.Contains("сок") || t.Contains("напиток")) return "food_drink.png";

            return "food_garnish.png";
        }

        public static string BgLight(string title)
        {
            string e = Emoji(title);
            switch (e)
            {
                case "☕": case "🥤": case "🧃": return "#F5EFE6";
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
                case "☕": case "🥤": case "🧃": return "#2E2820";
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