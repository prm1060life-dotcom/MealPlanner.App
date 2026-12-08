using System.Collections.Generic;

namespace MealPlanner.Core
{
    public static class AllergyInfo
    {
        // Отображаемое название
        public static string GetTitle(AllergyType a)
        {
            switch (a)
            {
                case AllergyType.Milk: return "Молоко / лактоза";
                case AllergyType.Cephalopod: return "Головоногие моллюски";
                case AllergyType.Gluten: return "Глютен";
                case AllergyType.Nuts: return "Орехи (древесные)";
                case AllergyType.Eggs: return "Яйца";
                case AllergyType.Fish: return "Рыба";
                case AllergyType.Seafood: return "Морепродукты";
                case AllergyType.Soy: return "Соя";
                case AllergyType.Honey: return "Мёд";
                case AllergyType.Citrus: return "Цитрусовые";
                case AllergyType.Peanuts: return "Арахис";
                case AllergyType.Sesame: return "Кунжут";
                case AllergyType.Celery: return "Сельдерей";
                case AllergyType.Mustard: return "Горчица";
                case AllergyType.Lupin: return "Люпин";
                case AllergyType.Sulfites: return "Сульфиты";
                case AllergyType.Chocolate: return "Шоколад / какао";
                case AllergyType.Strawberry: return "Клубника / ягоды";
                case AllergyType.Tomato: return "Томаты";
                case AllergyType.Corn: return "Кукуруза";
                case AllergyType.Mushrooms: return "Грибы";
                case AllergyType.Garlic: return "Чеснок / лук";
                case AllergyType.RedMeat: return "Красное мясо";
                default: return a.ToString();
            }
        }

        // Emoji для наглядности
        public static string GetIcon(AllergyType a)
        {
            switch (a)
            {
                case AllergyType.Milk: return "🥛";
                case AllergyType.Cephalopod: return "🦑";
                case AllergyType.Gluten: return "🌾";
                case AllergyType.Nuts: return "🌰";
                case AllergyType.Eggs: return "🥚";
                case AllergyType.Fish: return "🐟";
                case AllergyType.Seafood: return "🦐";
                case AllergyType.Soy: return "🫘";
                case AllergyType.Honey: return "🍯";
                case AllergyType.Citrus: return "🍋";
                case AllergyType.Peanuts: return "🥜";
                case AllergyType.Sesame: return "⚪";
                case AllergyType.Celery: return "🥬";
                case AllergyType.Mustard: return "🟡";
                case AllergyType.Lupin: return "🌱";
                case AllergyType.Sulfites: return "🧪";
                case AllergyType.Chocolate: return "🍫";
                case AllergyType.Strawberry: return "🍓";
                case AllergyType.Tomato: return "🍅";
                case AllergyType.Corn: return "🌽";
                case AllergyType.Mushrooms: return "🍄";
                case AllergyType.Garlic: return "🧄";
                case AllergyType.RedMeat: return "🥩";
                default: return "⚠️";
            }
        }

        // Подробное описание: где содержится аллерген
        public static string GetDescription(AllergyType a)
        {
            switch (a)
            {
                case AllergyType.Milk:
                    return "Молоко, творог, сметана, сыр, сливки, сливочное масло, кефир, йогурт, сгущёнка, молочный шоколад, сухое молоко.\n\nПри непереносимости лактозы выбирайте диету «Без лактозы» — безлактозные продукты подойдут.";
                case AllergyType.Gluten:
                
                    return "Пшеница, рожь, ячмень, мука, хлеб, макароны, манка, булгур, кускус, овсяные хлопья (если не маркированы «без глютена»), панировка, соевый соус, некоторые колбасы и соусы.";
                case AllergyType.Cephalopod:
                    return "Кальмар, каракатица, осьминог и их производные.\n\n" +
                           "⚠️ СКРЫТЫЕ ИСТОЧНИКИ:\n" +
                           "• Чернила каракатицы (squid ink, nero di seppia) — чёрная паста, ризотто, соусы\n" +
                           "• Паста с чернилами каракатицы\n" +
                           "• Ризотто nero\n" +
                           "• Сепия как краситель E153 (иногда)\n" +
                           "• Морские коктейли, паэлья с морепродуктами\n" +
                           "• Сушёный кальмар, снеки\n\n" +
                           "Перекрёстные реакции с другими моллюсками (мидии, устрицы, гребешки) встречаются часто. " +
                           "При аллергии на головоногих рекомендуется проверить реакцию на все моллюски.";
                case AllergyType.Nuts:
                    return "Грецкий орех, миндаль, фундук, кешью, фисташки, пекан, макадамия, кедровые орехи, ореховые пасты, урбеч, пралине, марципан.\n\nАрахис — отдельный аллерген (это бобовое).";
                case AllergyType.Eggs:
                    return "Яйца куриные и перепелиные, майонез, омлет, меренга, яичный порошок, некоторые макароны, выпечка, панировка, льезон.";
                case AllergyType.Fish:
                    return "Любая рыба: форель, семга, лосось, треска, сельдь, тунец, минтай, хек, скумбрия, карп, судак, рыбный соус, рыбные консервы, икра.";
                case AllergyType.Seafood:
                    return "Креветки, кальмары, мидии, осьминог, устрицы, крабы, крабовые палочки, морская капуста с добавками, чука, рыбные бульоны из морепродуктов.";
                case AllergyType.Soy:
                    return "Соевый соус, тофу, соевое молоко, соевый белок, соевый лецитин, мисо, темпе, эдамаме, многие полуфабрикаты и соусы.";
                case AllergyType.Honey:
                    return "Мёд, медовые соусы, выпечка с мёдом, батончики, гранола, медовуха, некоторые чаи и напитки.";
                case AllergyType.Citrus:
                    return "Лимон, апельсин, мандарин, грейпфрут, лайм, помело, цедра, лимонный сок, цитрусовые ароматизаторы.";
                case AllergyType.Peanuts:
                    return "Арахис, арахисовая паста, арахисовое масло, некоторые соусы (сатай, пад тай), снеки, восточные сладости, козинаки.";
                case AllergyType.Sesame:
                    return "Кунжут, тахини, хумус, кунжутное масло, посыпки для хлеба и булочек, халва, козинаки, некоторые соусы.";
                case AllergyType.Celery:
                    return "Сельдерей (стебли и корень), приправы, бульонные кубики, некоторые соусы, супы, салатные смеси, сельдерейная соль.";
                case AllergyType.Mustard:
                    return "Горчица, горчичный порошок, маринады, соусы, дрессинги для салатов, майонез, некоторые колбасы.";
                case AllergyType.Lupin:
                    return "Люпиновая мука, некоторые безглютеновые изделия, веганские продукты, выпечка (в ЕС обязателен к маркировке).";
                case AllergyType.Sulfites:
                    return "Сухофрукты, вино, консерванты E220–E228, некоторые соки, маринады, консервированные овощи, креветки.";
                case AllergyType.Chocolate:
                    return "Шоколад, какао-порошок, шоколадные конфеты, Nutella, какао-масло, шоколадная глазурь, десерты с какао.";
                case AllergyType.Strawberry:
                    return "Клубника, малина, черника, смородина, клюква, земляника, ежевика, ягодные джемы, морсы, йогурты с ягодами.";
                case AllergyType.Tomato:
                    return "Томаты, помидоры, томатная паста, кетчуп, томатный сок, соусы (болоньезе, сальса), пассата, вяленые томаты.";
                case AllergyType.Corn:
                    return "Кукуруза, кукурузный крахмал, кукурузное масло, попкорн, кукурузный сироп, кукурузная мука, полента, некоторые сладости.";
                case AllergyType.Mushrooms:
                    return "Шампиньоны, вешенки, опята, лисички, белые грибы, сушёные и замороженные грибы, грибные соусы и бульоны.";
                case AllergyType.Garlic:
                    return "Чеснок, лук репчатый, лук-порей, шалот, зелёный лук, чесночный порошок, луковый порошок, готовые приправы.";
                case AllergyType.RedMeat:
                    return "Говядина, свинина, баранина, телятина, мясной фарш, сало, колбасы, копчёности, мясные бульоны.\n\nАльтернативы: птица, рыба, бобовые.";
                default:
                    return "Информация об аллергене отсутствует.";
            }
        }

        // Ключевые слова для поиска аллергена в ингредиентах рецепта
        public static string[] GetKeywords(AllergyType a)
        {
            switch (a)
            {
                case AllergyType.Milk:
                    return new[] { "молоко", "творог", "сметан", "сыр", "сливк", "сливочн", "кефир", "йогурт", "сгущен", "сгущён" };
                case AllergyType.Gluten:
                    return new[] { "мука", "хлеб", "макарон", "спагетти", "лапша", "хлопья", "манка", "батон", "вермишель", "булгур", "кускус", "паниров", "лаваш" };
                case AllergyType.Cephalopod:
                    return new[] { "кальмар", "каракатиц", "осьминог", "чернил", "сепия",
                                   "squid ink", "nero", "seppia", "головоног" };
                case AllergyType.Nuts:
                    return new[] { "орех", "миндал", "фундук", "грецк", "кешью", "фисташ", "пекан", "макадам", "урбеч" };
                case AllergyType.Eggs:
                    return new[] { "яйц", "яичн", "желток", "меренга" };
                case AllergyType.Fish:
                    return new[] { "рыб", "форель", "семг", "лосос", "треск", "сельд", "тунец", "минтай", "хек", "скумбр", "карп", "судак", "икра" };
                case AllergyType.Seafood:
                    return new[] { "креветк", "кальмар", "мидии", "морепродукт", "осьминог",
                                   "устриц", "краб", "чука", "каракатиц", "чернил", "гребешок",
                                   "моллюск", "вонголе", "рапан" };
                case AllergyType.Soy:
                    return new[] { "соевый", "тофу", "соя", "соев", "мисо", "темпе" };
                case AllergyType.Honey:
                    return new[] { "мед ", "мёд", "медов" };
                case AllergyType.Citrus:
                    return new[] { "лимон", "апельсин", "мандарин", "грейпфрут", "цитрус", "лайм", "цедра" };
                case AllergyType.Peanuts:
                    return new[] { "арахис" };
                case AllergyType.Sesame:
                    return new[] { "кунжут", "тахини", "сезам", "халва" };
                case AllergyType.Celery:
                    return new[] { "сельдерей", "сельдер" };
                case AllergyType.Mustard:
                    return new[] { "горчиц", "горчичн" };
                case AllergyType.Lupin:
                    return new[] { "люпин" };
                case AllergyType.Sulfites:
                    return new[] { "сульфит", "диоксид серы", "e220", "е220", "консервант" };
                case AllergyType.Chocolate:
                    return new[] { "шоколад", "какао" };
                case AllergyType.Strawberry:
                    return new[] { "клубник", "малин", "черник", "смород", "клюкв", "ягод", "земляник", "ежевик" };
                case AllergyType.Tomato:
                    return new[] { "томат", "помидор", "кетчуп", "пассата" };
                case AllergyType.Corn:
                    return new[] { "кукуруз", "полента" };
                case AllergyType.Mushrooms:
                    return new[] { "гриб", "шампиньон", "вешенк", "опят", "лисичк" };
                case AllergyType.Garlic:
                    return new[] { "чеснок", "лук" };
                case AllergyType.RedMeat:
                    return new[] { "говядин", "свинин", "баранин", "телятин", "фарш", "сало", "колбас", "копчен", "бекон", "ветчин" };
                default:
                    return new string[0];
            }
        }

        // Все типы для UI (в порядке отображения)
        public static AllergyType[] GetAll()
        {
            return new[]
            {
                AllergyType.Milk, AllergyType.Gluten, AllergyType.Eggs,
                AllergyType.Nuts, AllergyType.Peanuts, AllergyType.Fish,
                AllergyType.Seafood, AllergyType.Soy, AllergyType.Sesame,
                AllergyType.Celery, AllergyType.Mustard, AllergyType.Lupin,
                AllergyType.Sulfites, AllergyType.Honey, AllergyType.Citrus,
                AllergyType.Chocolate, AllergyType.Strawberry, AllergyType.Tomato,
                AllergyType.Corn, AllergyType.Mushrooms, AllergyType.Garlic,
                AllergyType.RedMeat, AllergyType.Cephalopod

            };
        }

        // Определяем аллергены в рецепте по ингредиентам
        public static List<AllergyType> DetectInRecipe(Recipe recipe)
        {
            var found = new List<AllergyType>();
            if (recipe == null || recipe.Ingredients == null) return found;

            foreach (var allergy in GetAll())
            {
                var words = GetKeywords(allergy);
                bool hit = false;
                foreach (var ing in recipe.Ingredients)
                {
                    if (ing == null || string.IsNullOrEmpty(ing.ProductName)) continue;
                    string low = ing.ProductName.ToLower();
                    foreach (var w in words)
                    {
                        if (low.Contains(w)) { hit = true; break; }
                    }
                    if (hit) break;
                }
                if (hit) found.Add(allergy);
            }
            return found;
        }
    }
}