using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public static class IngredientNormalizer
    {
        // Кэш результатов нормализации — критично для скорости
        private static readonly Dictionary<string, string> NormalizeCache =
            new Dictionary<string, string>();
        // Составные продукты: проверяются ПЕРВЫМИ, до простых синонимов
        private class CompoundRule
        {
            public string Canonical;
            public string[] MustHave;      // хотя бы одно из этих слов
            public string[] Qualifiers;    // хотя бы одно из этих уточнений
            public string[] Blockers;      // если есть — не подходит

            public CompoundRule(string canon, string[] must, string[] qual, string[] block)
            {
                Canonical = canon; MustHave = must; Qualifiers = qual; Blockers = block;
            }
        }

        private static readonly List<CompoundRule> Compounds = new List<CompoundRule>
        {
            // ФАСОЛЬ: три разных продукта
            new CompoundRule("фасоль стручковая",
                new[] { "фасол" },
                new[] { "стручков", "спаржев", "зеленая фасоль", "зелёная фасоль", "замороженная фасоль" },
                new[] { "консерв", "сухая", "белая сухая", "красная сухая" }),

            new CompoundRule("фасоль консервированная",
                new[] { "фасол" },
                new[] { "консерв", "в томат", "в соусе", "готовая", "отварная", "в собственном соку",
                        "красная консерв", "белая консерв", "печеная фасоль" },
                new[] { "стручков", "сухая" }),

            // ГОРОШЕК / ГОРОХ
            new CompoundRule("горошек консервированный",
                new[] { "горошек", "горох" },
                new[] { "зелен", "зелён", "консерв", "сладк" },
                new[] { "сухой", "колотый", "цельный сухой" }),

            // КУКУРУЗА
            new CompoundRule("кукуруза консервированная",
                new[] { "кукуруз" },
                new[] { "консерв", "сладк", "сахарн", "зерн" },
                new[] { "крупа", "мука", "хлопья", "палочк", "крахмал" }),

            new CompoundRule("кукурузная крупа",
                new[] { "кукуруз" },
                new[] { "крупа", "полента" },
                null),

            // ОГУРЦЫ: свежие vs солёные
            new CompoundRule("огурец консервированный",
                new[] { "огур" },
                new[] { "солен", "солён", "маринован", "консерв", "корнишон", "квашен", "в рассоле" },
                new[] { "свеж", "грунтов" }),

            // КАПУСТА: свежая vs квашеная
            new CompoundRule("капуста квашеная",
                new[] { "капуст" },
                new[] { "квашен", "солен", "солён", "ферментир" },
                null),

            // ТОМАТЫ: свежие vs паста vs консерв
            new CompoundRule("томатная паста",
                new[] { "томат", "помидор" },
                new[] { "паста", "пюре", "passata", "концентрат" },
                new[] { "сок", "свеж" }),

            new CompoundRule("помидоры консервированные",
                new[] { "томат", "помидор" },
                new[] { "в собственном соку", "вялен", "сушен", "консерв", "резаные в соке" },
                new[] { "паста", "пюре", "сок", "свеж", "кетчуп" }),

            // МОЛОКО: обычное vs сгущёнка
            new CompoundRule("сгущенное молоко",
                new[] { "молок", "сгущ" },
                new[] { "сгущ", "конденсир", "condensed" },
                null),

            // СЛИВКИ vs сметана — не путать
            new CompoundRule("сливки",
                new[] { "сливк" },
                new[] { "питьев", "для взбиван", "10%", "20%", "33%", "cream" },
                null),

            // МАСЛО: сливочное vs растительное
            new CompoundRule("масло сливочное",
                new[] { "масл" },
                new[] { "сливочн", "крестьянск", "butter", "82,5", "72,5" },
                new[] { "растительн", "подсолнечн", "оливков", "кукурузн" }),

            new CompoundRule("масло оливковое",
                new[] { "масл" },
                new[] { "оливков", "olive", "extra virgin" },
                null),

            new CompoundRule("масло подсолнечное",
                new[] { "масл" },
                new[] { "подсолнечн", "растительн", "sunflower", "для жарки" },
                new[] { "сливочн", "оливков" }),

            // РЫБА: конкретные виды остаются как "рыба", но копчёная отдельно
            new CompoundRule("рыба копченая",
                new[] { "рыб", "сельд", "скумбр", "лосос", "форел", "сайр", "ставрид" },
                new[] { "копчен", "копчён", "холодного копчения", "горячего копчения" },
                null),

            new CompoundRule("сельдь",
                new[] { "сельд", "селед" },
                new[] { "солен", "солён", "в масле", "филе", "пресерв" },
                new[] { "копчен" }),

            // СЫР: твёрдый vs плавленый vs творожный
            new CompoundRule("сыр плавленый",
                new[] { "сыр" },
                new[] { "плавлен", "процесс", "мягкий плавлен" },
                null),

            new CompoundRule("сыр творожный",
                new[] { "сыр" },
                new[] { "творожн", "крем-сыр", "филадельф", "рикотта", "маскарпоне" },
                null),

            // ЙОГУРТ: питьевой vs густой
            new CompoundRule("йогурт питьевой",
                new[] { "йогурт" },
                new[] { "питьев", "питний", "активиа питьев" },
                null),

            // ХЛЕБ vs хлебцы
            new CompoundRule("хлебцы",
                new[] { "хлеб" },
                new[] { "хлебцы", "хрустящ", "цельнозерновые хлебц" },
                null),
        };

        private static readonly Dictionary<string, string[]> Synonyms =
            new Dictionary<string, string[]>
        {
            { "куриное филе", new[] { "курица", "куриное", "куриная", "куриный", "цыпленок", "цыплёнок",
                "грудка куриная", "филе куриное", "окорочок", "голень куриная", "бедро куриное",
                "крыло куриное", "крылышки", "ножки куриные", "четверть куриная", "тушка курицы",
                "broiler", "chicken" } },
            { "индейка", new[] { "индейки", "филе индейки", "грудка индейки", "turkey" } },
            { "говядина", new[] { "говяжий", "говяжья", "говяжье", "телятина", "вырезка говяжья",
                "мякоть говядины", "beef", "антрекот", "ромштекс" } },
            { "свинина", new[] { "свиной", "свиная", "свиное", "поросенок", "окорок свиной",
                "шея свиная", "корейка", "pork", "грудинка свиная" } },
            { "баранина", new[] { "бараний", "баранья", "ягнятина", "lamb" } },
            { "фарш", new[] { "фарш мясной", "фарш домашний", "фарш свино-говяжий", "мясо рубленое" } },
            { "печень", new[] { "печень говяжья", "печень куриная", "печень свиная", "liver" } },
            { "рыба", new[] { "треска", "минтай", "хек", "форель", "скумбрия", "семга", "сёмга",
                "судак", "окунь", "тилапия", "кета", "горбуша", "сайра", "камбала", "пикша",
                "путассу", "мойва", "килька", "ставрида", "лосось", "fish", "рыбное филе", "филе рыбы" } },
            { "креветки", new[] { "креветка", "shrimp", "prawn" } },
            { "кальмар", new[] { "кальмары", "squid" } },

            { "гречка", new[] { "гречневая", "гречневый", "гречневая крупа", "крупа гречневая",
                "ядрица", "греча", "buckwheat", "продел гречневый" } },
            { "рис", new[] { "рисовый", "рисовая", "rice", "рис длиннозерный", "рис круглый",
                "рис пропаренный", "басмати", "арборио" } },
            { "овсяные хлопья", new[] { "овсянка", "овсяные", "геркулес", "хлопья овсяные",
                "oat", "oats", "овсяный", "толокно" } },
            { "макароны", new[] { "макаронные", "спагетти", "паста", "вермишель", "пенне",
                "фузилли", "лапша", "pasta", "spaghetti", "рожки", "ракушки", "перья" } },
            { "мука", new[] { "мука пшеничная", "мука ржаная", "flour", "манка", "манная крупа",
                "крупа манная", "пшено", "пшенная", "перловка", "перловая", "ячневая",
                "полба", "булгур", "кускус" } },
            { "чечевица", new[] { "чечевичная", "lentil" } },
            { "нут", new[] { "chickpea", "турецкий горох", "бараний горох" } },
            { "фасоль", new[] { "фасоль сухая", "фасоль белая", "фасоль красная", "beans dry" } },
            { "горох", new[] { "горох сухой", "горох колотый", "peas dry" } },

            { "молоко", new[] { "milk", "молоко коровье", "молоко пастеризованное", "молоко ультрапастер" } },
            { "творог", new[] { "творожный продукт", "cottage cheese", "творожок" } },
            { "сметана", new[] { "sour cream", "сметанка" } },
            { "сыр", new[] { "cheese", "сыр твердый", "сыр твёрдый", "гауда", "российский сыр",
                "голландский", "моцарелла", "пармезан", "чеддер", "сулугуни", "брынза", "фета" } },
            { "кефир", new[] { "kefir", "простокваша", "ряженка" } },
            { "йогурт", new[] { "yogurt", "yoghurt", "йогурт натуральный", "йогурт густой" } },
            { "масло сливочное", new[] { "масло сладко-сливочное", "butter", "масло крестьянское" } },

            { "яйца", new[] { "яйцо", "яичный", "egg", "eggs", "яйцо куриное", "яйца куриные" } },

            { "картофель", new[] { "картошка", "potato", "картофельный", "клубни картофеля" } },
            { "морковь", new[] { "морковка", "carrot", "морковный" } },
            { "лук", new[] { "onion", "лук репчатый", "репчатый лук", "лучок", "шалот" } },
            { "чеснок", new[] { "garlic", "чесночок" } },
            { "капуста", new[] { "cabbage", "белокочанная", "краснокочанная", "капустный",
                "капуста свежая", "пекинская капуста", "савойская" } },
            { "свекла", new[] { "свёкла", "beet", "beetroot", "свекольный" } },
            { "огурец", new[] { "огурцы", "cucumber", "огурчик", "огуречный", "огурцы свежие" } },
            { "помидор", new[] { "помидоры", "томат", "томаты", "tomato", "черри", "помидоры свежие" } },
            { "перец", new[] { "перец болгарский", "болгарский перец", "paprika", "сладкий перец" } },
            { "тыква", new[] { "pumpkin", "тыквенная мякоть", "мякоть тыквы" } },
            { "грибы", new[] { "шампиньоны", "шампиньон", "вешенки", "mushroom", "опята",
                "лисички", "белые грибы", "подберезовики", "подосиновики" } },
            { "овощная смесь", new[] { "овощи", "овощной микс", "замороженные овощи",
                "кабачок", "кабачки", "цукини", "баклажан", "баклажаны", "брокколи",
                "цветная капуста", "спаржа" } },
            { "зелень", new[] { "петрушка", "укроп", "базилик", "кинза", "салат листовой",
                "руккола", "шпинат", "зеленый лук", "herbs", "parsley", "dill" } },

            { "яблоко", new[] { "яблоки", "apple", "яблочный" } },
            { "банан", new[] { "бананы", "banana" } },
            { "груша", new[] { "груши", "pear" } },
            { "апельсин", new[] { "апельсины", "orange", "мандарин", "мандарины" } },
            { "лимон", new[] { "lemon", "лимонный сок", "сок лимона" } },
            { "ягоды", new[] { "клубника", "малина", "черника", "смородина", "вишня",
                "клюква", "брусника", "голубика", "ежевика", "berries", "ягодная смесь" } },
            { "изюм", new[] { "raisin", "сушеный виноград", "кишмиш" } },

            { "орехи", new[] { "грецкий орех", "миндаль", "фундук", "кешью", "nuts",
                "walnut", "almond", "ореховая смесь" } },
            { "арахис", new[] { "peanut", "земляной орех" } },
            { "мёд", new[] { "мед", "honey" } },
            { "сахар", new[] { "sugar", "сахарный песок", "сахароза" } },
            { "соль", new[] { "salt", "соль поваренная", "соль пищевая" } },
            { "хлеб", new[] { "bread", "батон", "булка", "лаваш", "лепешка" } },
            { "шоколад", new[] { "chocolate" } },
            { "какао", new[] { "cocoa", "какао порошок", "какао-порошок" } },
            { "кетчуп", new[] { "ketchup", "томатный соус" } },

            // Напитки
            { "чай", new[] { "tea", "чай черный", "чай зелёный", "чай зеленый" } },
            { "кофе", new[] { "coffee", "кофе растворимый", "кофе молотый" } },
            { "вода", new[] { "water", "вода питьевая", "вода минеральная" } },
            { "сок", new[] { "juice", "сок яблочный", "сок апельсиновый", "сок мультифрукт" } },
            { "компот", new[] { "compote" } },
            { "морс", new[] { "mors" } }
        };

        private static readonly string[] ExcludeMarkers =
        {
            "хлеб", "батон", "булк", "лаваш", "лепешк",
            "бульон", "шоколад", "печенье", "конфет", "торт", "пирог", "кекс",
            "семечк", "семечки", "батончик", "хлопья быстр", "завтрак сух",
            "напиток", "сырок", "сыр глазирован", "десерт", "мороженое",
            "соус", "кетчуп", "майонез", "заправк", "маринад",
            "чипсы", "снек", "крекер", "вафл", "пряник", "зефир", "мармелад",
            "колбас", "сосиск", "сардельк", "ветчин",
            "пресерв", "икра", "паштет",
            "приправ", "специ", "смесь перцев", "бульонн кубик"
        };

        private static readonly string[] AdjectiveTraps =
        {
            "тыквенно", "тыквенный", "тыквенная", "тыквенное",
            "гречишный", "гречишная", "гречишное",
            "молочный шоколад", "молочная шоколад",
            "куриный бульон", "куриный суп", "куриная приправ",
            "овсяное печенье", "овсяный кисель",
            "рисовая бумага", "рисовый напиток",
            "кокосов", "миндальн", "орехов паст",
            "морковн по-корейски", "морковь по-корейски",
            "кукурузные палочки", "кукурузный крахмал"
        };

        private static bool HasAny(string text, string[] words)
        {
            if (words == null) return false;
            foreach (var w in words)
                if (text.Contains(w)) return true;
            return false;
        }

        public static string Normalize(string productName)
        {
            if (string.IsNullOrWhiteSpace(productName)) return "";
            string low = productName.ToLower().Trim();

            string cached;
            if (NormalizeCache.TryGetValue(low, out cached)) return cached;

            string result = NormalizeCore(low);
            NormalizeCache[low] = result;
            return result;
        }

        private static string NormalizeCore(string low)
        {
            return NormalizeUncached(low);
        }


        private static string NormalizeUncached(string low)
        {
            // 1. Составные правила — приоритет
            foreach (var rule in Compounds)
            {
                if (!HasAny(low, rule.MustHave)) continue;
                if (HasAny(low, rule.Blockers)) continue;
                if (HasAny(low, rule.Qualifiers)) return rule.Canonical;
            }

            // 2. Точное совпадение с каноном
            if (Synonyms.ContainsKey(low)) return low;

            // 3. Точное совпадение с синонимом
            foreach (var kv in Synonyms)
                foreach (var syn in kv.Value)
                    if (low == syn) return kv.Key;

            // 4. Вхождение канона или синонима
            foreach (var kv in Synonyms)
            {
                if (low.Contains(kv.Key)) return kv.Key;
                foreach (var syn in kv.Value)
                    if (syn.Length >= 4 && low.Contains(syn)) return kv.Key;
            }

            return low;
        }

        public static bool MatchesQuery(string query, string productName)
        {
            if (string.IsNullOrWhiteSpace(query) || string.IsNullOrWhiteSpace(productName))
                return false;

            string q = query.ToLower().Trim();
            string p = productName.ToLower().Trim();

            // Нормализуем ОБА и сравниваем каноны — самый надёжный способ
            string qCanon = Normalize(q);
            string pCanon = Normalize(p);
            if (qCanon == pCanon && !string.IsNullOrEmpty(qCanon)) return true;

            // Ловушки-прилагательные
            foreach (var trap in AdjectiveTraps)
                if (p.Contains(trap) && !q.Contains(trap)) return false;

            // Маркеры исключения
            foreach (var marker in ExcludeMarkers)
            {
                if (p.Contains(marker))
                {
                    bool queryIsThisType = q.Contains(marker) || marker.Contains(q);
                    if (!queryIsThisType) return false;
                }
            }

            if (p.Contains(q)) return true;
            if (p.Contains(qCanon)) return true;

            string[] syns;
            if (Synonyms.TryGetValue(qCanon, out syns))
                foreach (var s in syns)
                    if (s.Length >= 4 && p.Contains(s)) return true;

            return false;
        }

        public static string DisplayName(string productName)
        {
            if (string.IsNullOrWhiteSpace(productName)) return "";
            string canon = Normalize(productName);
            if (string.IsNullOrEmpty(canon)) return productName;
            return char.ToUpper(canon[0]) + canon.Substring(1);
        }

        public static List<string> GetSearchTerms(string productName)
        {
            var terms = new List<string>();
            if (string.IsNullOrWhiteSpace(productName)) return terms;

            string canon = Normalize(productName);
            terms.Add(canon);

            string[] syns;
            if (Synonyms.TryGetValue(canon, out syns))
                foreach (var s in syns) terms.Add(s);

            return terms;
        }

        public static ProductKind DetectKind(string productName)
        {
            return ProductKindHelper.Detect(productName);
        }

        public static CucumberSort DetectCucumberSort(string productName)
        {
            return CucumberSortHelper.Detect(productName);
        }

        public static ProductKind KindByCategory(int categoryId)
        {
            // Заморозка
            if (categoryId >= 1000 && categoryId < 1100) return ProductKind.Frozen;
            // Консервы
            if (categoryId >= 2000 && categoryId < 2100) return ProductKind.Canned;
            // Соленья
            if (categoryId >= 3000 && categoryId < 3100) return ProductKind.Pickled;
            // Сушёное
            if (categoryId >= 4000 && categoryId < 4100) return ProductKind.Dried;
            // Копчёности
            if (categoryId >= 5000 && categoryId < 5100) return ProductKind.Smoked;
            // Кулинария
            if (categoryId >= 6000 && categoryId < 6100) return ProductKind.Cooked;

            return ProductKind.Fresh;
        }

        public static ProductKind KindByCategory(string category)
        {
            if (string.IsNullOrWhiteSpace(category)) return ProductKind.Fresh;

            int id;
            if (int.TryParse(category.Trim(), out id)) return KindByCategory(id);

            string c = category.ToLower().Trim();
            if (c.Contains("замороз") || c.Contains("frozen")) return ProductKind.Frozen;
            if (c.Contains("консерв") || c.Contains("пресерв")) return ProductKind.Canned;
            if (c.Contains("маринад") || c.Contains("солен") || c.Contains("квашен")) return ProductKind.Pickled;
            if (c.Contains("сухофрукт") || c.Contains("сушен") || c.Contains("вялен")) return ProductKind.Dried;
            if (c.Contains("копчен") || c.Contains("деликатес")) return ProductKind.Smoked;
            if (c.Contains("готов") || c.Contains("кулинар")) return ProductKind.Cooked;

            return ProductKind.Fresh;
        }

        // Отдел магазина для списка покупок
        public static string ShoppingDepartment(string productName)
        {
            string canon = Normalize(productName);

            switch (canon)
            {
                // ОВОЩИ — включая консервированные бобовые
                case "фасоль стручковая":
                case "фасоль консервированная":
                case "горошек консервированный":
                case "кукуруза консервированная":
                case "помидоры консервированные":
                case "огурец консервированный":
                case "капуста квашеная":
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
                case "томатная паста":
                    return "Овощи и зелень";

                case "яблоко":
                case "банан":
                case "груша":
                case "апельсин":
                case "лимон":
                case "ягоды":
                    return "Фрукты";

                case "куриное филе":
                case "индейка":
                case "говядина":
                case "свинина":
                case "баранина":
                case "фарш":
                case "печень":
                    return "Мясо и птица";

                case "рыба":
                case "рыба копченая":
                case "сельдь":
                case "креветки":
                case "кальмар":
                    return "Рыба";

                case "молоко":
                case "творог":
                case "сметана":
                case "сыр":
                case "сыр плавленый":
                case "сыр творожный":
                case "кефир":
                case "йогурт":
                case "йогурт питьевой":
                case "сливки":
                case "масло сливочное":
                case "сгущенное молоко":
                    return "Молочное";

                case "яйца":
                    return "Яйца";

                // КРУПЫ — только сухие
                case "гречка":
                case "рис":
                case "овсяные хлопья":
                case "мука":
                case "кукурузная крупа":
                case "чечевица":
                case "нут":
                case "фасоль":
                case "горох":
                    return "Крупы и мука";

                case "макароны":
                    return "Макароны";

                case "масло подсолнечное":
                case "масло оливковое":
                case "сахар":
                case "соль":
                case "кетчуп":
                    return "Бакалея";

                case "хлеб":
                case "хлебцы":
                    return "Хлеб";

                case "орехи":
                case "арахис":
                case "изюм":
                case "мёд":
                case "шоколад":
                case "какао":
                    return "Сладости и орехи";

                case "чай":
                case "кофе":
                case "вода":
                case "сок":
                case "компот":
                case "морс":
                    return "Напитки";

                default:
                    return "Прочее";
            }
        }
        // === ВЗАИМОЗАМЕНЯЕМЫЕ ПРОДУКТЫ ===
        private static readonly Dictionary<string, string[]> Substitutes =
            new Dictionary<string, string[]>
        {
            // Масла растительные — полностью взаимозаменяемы
            { "масло подсолнечное", new[] { "масло оливковое" } },
            { "масло оливковое", new[] { "масло подсолнечное" } },

            // Кисломолочное для заправок и соусов
            { "сметана", new[] { "йогурт" } },
            { "йогурт", new[] { "сметана" } },

            // Молоко и сливки в небольших количествах
            { "сливки", new[] { "молоко" } },

            // Крупы-гарниры
            { "гречка", new[] { "рис", "макароны" } },
            { "рис", new[] { "гречка", "макароны" } },

            // Лук
            { "лук", new[] { "зелень" } },

            // Лимонный сок
            { "лимон", new[] { "сок" } }
        };

        // Коэффициент замены: сколько заменителя нужно вместо оригинала
        private static readonly Dictionary<string, double> SubstituteRatio =
            new Dictionary<string, double>
        {
            { "масло подсолнечное|масло оливковое", 1.0 },
            { "масло оливковое|масло подсолнечное", 1.0 },
            { "сметана|йогурт", 1.2 },      // йогурт менее жирный — нужно больше
            { "йогурт|сметана", 0.85 },
            { "сливки|молоко", 1.5 },
            { "гречка|рис", 1.0 },
            { "гречка|макароны", 1.1 },
            { "рис|гречка", 1.0 },
            { "рис|макароны", 1.1 },
            { "лук|зелень", 0.5 },
            { "лимон|сок", 1.5 }
        };

        public static List<string> GetSubstitutes(string canonical)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(canonical)) return list;
            string[] subs;
            if (Substitutes.TryGetValue(canonical, out subs))
                foreach (var s in subs) list.Add(s);
            return list;
        }

        public static double GetSubstituteRatio(string from, string to)
        {
            string key = from + "|" + to;
            double r;
            if (SubstituteRatio.TryGetValue(key, out r)) return r;
            return 1.0;
        }

        // Есть ли замена в кладовке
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

        // Сколько доступно с учётом заменителей (в эквиваленте оригинала)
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
                // если заменителя нужно больше (ratio>1) — его эквивалент меньше
                total += have / ratio;
            }
            return total;
        }
    }
}