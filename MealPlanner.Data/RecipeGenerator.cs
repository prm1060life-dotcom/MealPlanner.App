using System;
using System.Collections.Generic;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    /// <summary>
    /// Генератор рецептов. Вызывается ТОЛЬКО один раз при инициализации базы.
    /// Содержит всю логику построения ~2000 рецептов с детальными инструкциями.
    /// </summary>
    internal static class RecipeGenerator
    {
        private static int _id = 1;

        // === ВСПОМОГАТЕЛЬНЫЕ КЛАССЫ ===
        private class GrainInfo
        {
            public string Name, Ing;
            public double G;
            public int Min;
            public GrainInfo(string n, string i, double g, int m) { Name = n; Ing = i; G = g; Min = m; }
        }

        private class PorridgeVariant
        {
            public string Suffix, Liquid, Add;
            public double Lq, Ag, Butter;
            public PorridgeVariant(string s, string l, double lq, string a, double ag, double b)
            { Suffix = s; Liquid = l; Lq = lq; Add = a; Ag = ag; Butter = b; }
        }

        private class FillingInfo
        {
            public string Name, Ing;
            public double G;
            public FillingInfo(string n, string i, double g) { Name = n; Ing = i; G = g; }
        }

        private class ExtraDish
        {
            public string Title;
            public int Minutes, ExtraType;
            public ExtraDish(string t, int m, int e) { Title = t; Minutes = m; ExtraType = e; }
        }

        private class SoupBase
        {
            public string Name;
            public string[] Variants;
            public SoupBase(string n, string[] v) { Name = n; Variants = v; }
        }

        private class MeatInfo
        {
            public string Name, Ing;
            public double G;
            public MeatInfo(string n, string i, double g) { Name = n; Ing = i; G = g; }
        }

        private class CookMethod
        {
            public string Name;
            public int Minutes;
            public bool UseFlour;
            public double Oil;
            public CookMethod(string n, int m, bool f, double o)
            { Name = n; Minutes = m; UseFlour = f; Oil = o; }
        }

        private class DoughInfo
        {
            public string Name;
            public double Flour, Milk, Egg, Oil;
            public int Minutes;
            public DoughInfo(string n, double f, double m, double e, int min, double o)
            { Name = n; Flour = f; Milk = m; Egg = e; Minutes = min; Oil = o; }
        }

        // === УТИЛИТЫ ===
        private static Ingredient I(string name, double grams)
        {
            return new Ingredient { ProductName = name, AmountGrams = grams };
        }

        private static Recipe Make(string title, string tech, int minutes,
            DietType[] diets, params Ingredient[] ings)
        {
            var r = new Recipe
            {
                Id = _id++,
                Title = title,
                Instructions = tech,
                CookTimeMinutes = minutes,
                Portions = 1,
                Ingredients = new List<Ingredient>(ings)
            };
            if (diets != null) foreach (var d in diets) r.SuitableDiets.Add(d);
            NutritionTable.ApplyTo(r);
            return r;
        }

        private static readonly DietType[] Veg = { DietType.Vegetarian };
        private static readonly DietType[] Vegan = { DietType.Vegan, DietType.Vegetarian };
        private static readonly DietType[] HighP = { DietType.HighProtein };
        private static readonly DietType[] Halal = { DietType.Halal };

        // === ТОЧКА ВХОДА ===
        public static List<Recipe> GenerateAll()
        {
            _id = 1;
            var L = new List<Recipe>();
            BuildPorridge(L);
            BuildEggs(L);
            BuildCurd(L);
            BuildSoups(L);
            BuildMeat(L);
            BuildFish(L);
            BuildGarnish(L);
            BuildSalads(L);
            BuildBakery(L);
            BuildDrinks(L);
            // НЕ ДЛЯ ПЛАНИРОВАНИЯ — только справочник:
            // BuildSandwiches(L);
            // BuildSauces(L);
            // BuildPreserves(L);
            return L;
        }

        // ========== КАШИ: 12 × 16 = 192 ==========
        private static void BuildPorridge(List<Recipe> L)
        {
            var grains = new List<GrainInfo>
            {
                new GrainInfo("Овсяная", "овсяные хлопья", 60, 10),
                new GrainInfo("Гречневая", "гречка", 70, 25),
                new GrainInfo("Рисовая", "рис", 70, 25),
                new GrainInfo("Манная", "мука", 55, 15),
                new GrainInfo("Пшённая", "мука", 60, 30),
                new GrainInfo("Кукурузная", "мука", 60, 40),
                new GrainInfo("Перловая", "гречка", 70, 50),
                new GrainInfo("Ячневая", "гречка", 70, 35),
                new GrainInfo("Полбяная", "гречка", 70, 40),
                new GrainInfo("Булгур", "гречка", 65, 20),
                new GrainInfo("Кускус", "гречка", 60, 8),
                new GrainInfo("Киноа", "рис", 60, 18)
            };
            var variants = new List<PorridgeVariant>
            {
                new PorridgeVariant("каша на молоке", "молоко", 220, "", 0, 8),
                new PorridgeVariant("каша на воде", "", 0, "", 0, 8),
                new PorridgeVariant("каша с бананом", "молоко", 200, "банан", 100, 5),
                new PorridgeVariant("каша с яблоком", "молоко", 200, "яблоко", 120, 5),
                new PorridgeVariant("каша с ягодами", "молоко", 200, "ягоды", 80, 5),
                new PorridgeVariant("каша с изюмом", "молоко", 200, "изюм", 30, 5),
                new PorridgeVariant("каша с мёдом", "молоко", 200, "мёд", 20, 5),
                new PorridgeVariant("каша с орехами", "молоко", 200, "орехи", 20, 5),
                new PorridgeVariant("каша с тыквой", "молоко", 180, "тыква", 150, 5),
                new PorridgeVariant("каша со сметаной", "молоко", 180, "сметана", 30, 0),
                new PorridgeVariant("каша с сыром", "молоко", 200, "сыр", 30, 5),
                new PorridgeVariant("каша с курагой", "молоко", 200, "изюм", 30, 5),
                new PorridgeVariant("каша с черносливом", "молоко", 200, "изюм", 30, 5),
                new PorridgeVariant("каша с грушей", "молоко", 200, "груша", 120, 5),
                new PorridgeVariant("каша с корицей", "молоко", 220, "сахар", 10, 6),
                new PorridgeVariant("каша с творогом", "молоко", 180, "творог", 80, 5)
            };
            foreach (var g in grains)
                foreach (var v in variants)
                {
                    var ings = new List<Ingredient>();
                    ings.Add(I(g.Ing, g.G));
                    if (!string.IsNullOrEmpty(v.Liquid)) ings.Add(I(v.Liquid, v.Lq));
                    if (!string.IsNullOrEmpty(v.Add)) ings.Add(I(v.Add, v.Ag));
                    if (v.Butter > 0) ings.Add(I("масло сливочное", v.Butter));
                    L.Add(Make(g.Name + " " + v.Suffix,
                        CookingInstructions.Porridge(g.Name, v.Liquid, v.Add, g.Min),
                        g.Min + 10, Veg, ings.ToArray()));
                }
        }

        // ========== ЯЙЦА: 16×3 + 20 = 68 ==========
        private static void BuildEggs(List<Recipe> L)
        {
            var fillings = new List<FillingInfo>
            {
                new FillingInfo("натуральный", "", 0),
                new FillingInfo("с сыром", "сыр", 30),
                new FillingInfo("с помидорами", "помидор", 120),
                new FillingInfo("с грибами", "грибы", 100),
                new FillingInfo("с овощами", "овощная смесь", 120),
                new FillingInfo("с зеленью", "зелень", 20),
                new FillingInfo("с луком", "лук", 40),
                new FillingInfo("с картофелем", "картофель", 150),
                new FillingInfo("с курицей", "куриное филе", 100),
                new FillingInfo("с творогом", "творог", 80),
                new FillingInfo("с перцем", "перец", 100),
                new FillingInfo("с кабачком", "овощная смесь", 120),
                new FillingInfo("с капустой", "капуста", 100),
                new FillingInfo("с фасолью", "фасоль консервированная", 100),
                new FillingInfo("с кукурузой", "кукуруза консервированная", 80),
                new FillingInfo("с рыбой", "рыба", 90)
            };
            foreach (var f in fillings)
            {
                var ings = new List<Ingredient>();
                ings.Add(I("яйца", 150));
                ings.Add(I("молоко", 50));
                ings.Add(I("масло сливочное", 8));
                if (!string.IsNullOrEmpty(f.Ing)) ings.Add(I(f.Ing, f.G));
                L.Add(Make("Омлет " + f.Name, CookingInstructions.Omelette(f.Ing), 15, Veg, ings.ToArray()));
            }
            foreach (var f in fillings)
            {
                var ings = new List<Ingredient>();
                ings.Add(I("яйца", 160));
                ings.Add(I("масло сливочное", 10));
                if (!string.IsNullOrEmpty(f.Ing)) ings.Add(I(f.Ing, f.G));
                L.Add(Make("Яичница " + f.Name, CookingInstructions.FriedEggs(f.Ing), 10, Veg, ings.ToArray()));
            }
            foreach (var f in fillings)
            {
                var ings = new List<Ingredient>();
                ings.Add(I("яйца", 150));
                ings.Add(I("масло сливочное", 12));
                if (!string.IsNullOrEmpty(f.Ing)) ings.Add(I(f.Ing, f.G * 0.7));
                L.Add(Make("Скрэмбл " + f.Name, CookingInstructions.Scramble(f.Ing), 10, Veg, ings.ToArray()));
            }
            var extra = new List<ExtraDish>
            {
                new ExtraDish("Яйца варёные всмятку", 6, 0),
                new ExtraDish("Яйца варёные вкрутую", 10, 0),
                new ExtraDish("Яйца пашот классические", 5, 0),
                new ExtraDish("Яичная кашка", 12, 1),
                new ExtraDish("Омлет паровой", 20, 3),
                new ExtraDish("Омлет запечённый в форме", 25, 1),
                new ExtraDish("Яйца фаршированные сыром", 15, 4),
                new ExtraDish("Яйца фаршированные грибами", 20, 5),
                new ExtraDish("Яйца по-шотландски", 25, 6),
                new ExtraDish("Яичные маффины с овощами", 25, 7),
                new ExtraDish("Фриттата с картофелем", 30, 8),
                new ExtraDish("Яйца в томатном соусе", 20, 9),
                new ExtraDish("Шакшука классическая", 25, 9),
                new ExtraDish("Яичный рулет с творогом", 25, 4),
                new ExtraDish("Яйца бенедикт", 20, 10),
                new ExtraDish("Омлет с молоком по-детски", 15, 3),
                new ExtraDish("Яичница глазунья двойная", 8, 0),
                new ExtraDish("Яйца маринованные", 15, 11),
                new ExtraDish("Яичный салат", 15, 4),
                new ExtraDish("Яйца в сметане запечённые", 25, 4)
            };
            foreach (var e in extra)
            {
                var ings = new List<Ingredient>();
                ings.Add(I("яйца", 150));
                if (e.ExtraType == 1) ings.Add(I("масло сливочное", 10));
                if (e.ExtraType == 3) ings.Add(I("молоко", 60));
                if (e.ExtraType == 4) { ings.Add(I("сыр", 40)); ings.Add(I("сметана", 20)); }
                if (e.ExtraType == 5) { ings.Add(I("грибы", 80)); ings.Add(I("лук", 20)); }
                if (e.ExtraType == 6) { ings.Add(I("фарш", 100)); ings.Add(I("мука", 20)); }
                if (e.ExtraType == 7) { ings.Add(I("овощная смесь", 120)); ings.Add(I("сыр", 30)); }
                if (e.ExtraType == 8) { ings.Add(I("картофель", 150)); ings.Add(I("лук", 30)); }
                if (e.ExtraType == 9) { ings.Add(I("помидор", 150)); ings.Add(I("перец", 80)); ings.Add(I("лук", 30)); }
                if (e.ExtraType == 10) { ings.Add(I("хлеб", 50)); ings.Add(I("масло сливочное", 20)); }
                if (e.ExtraType == 11) { ings.Add(I("свекла", 50)); ings.Add(I("сахар", 10)); }
                L.Add(Make(e.Title, CookingInstructions.Classic(e.Title), e.Minutes, Veg, ings.ToArray()));
            }
        }

        // ========== ТВОРОЖНОЕ: 16×3 + 44 = 92 ==========
        private static void BuildCurd(List<Recipe> L)
        {
            var adds = new List<FillingInfo>
            {
                new FillingInfo("со сметаной", "сметана", 30),
                new FillingInfo("с бананом", "банан", 120),
                new FillingInfo("с ягодами", "ягоды", 80),
                new FillingInfo("с яблоком", "яблоко", 120),
                new FillingInfo("с мёдом", "мёд", 20),
                new FillingInfo("с орехами", "орехи", 20),
                new FillingInfo("с изюмом", "изюм", 30),
                new FillingInfo("с огурцом и зеленью", "огурец", 100),
                new FillingInfo("с сахаром", "сахар", 15),
                new FillingInfo("с молоком", "молоко", 100),
                new FillingInfo("с грушей", "груша", 120),
                new FillingInfo("с курагой", "изюм", 30),
                new FillingInfo("с черносливом", "изюм", 30),
                new FillingInfo("с тыквой", "тыква", 130),
                new FillingInfo("с какао", "какао", 10),
                new FillingInfo("с зеленью", "зелень", 20)
            };
            foreach (var a in adds)
                L.Add(Make("Творог " + a.Name, CookingInstructions.CurdMix(a.Ing), 10, Veg,
                    I("творог", 200), I(a.Ing, a.G)));
            foreach (var a in adds)
            {
                if (a.Ing == "огурец" || a.Ing == "молоко" || a.Ing == "зелень") continue;
                L.Add(Make("Сырники " + a.Name, CookingInstructions.Syrniki(a.Ing), 30, Veg,
                    I("творог", 200), I("яйца", 40), I("мука", 30),
                    I(a.Ing, a.G * 0.6), I("масло подсолнечное", 10)));
            }
            foreach (var a in adds)
            {
                if (a.Ing == "огурец" || a.Ing == "зелень") continue;
                L.Add(Make("Творожная запеканка " + a.Name, CookingInstructions.CurdBake(a.Ing), 50, Veg,
                    I("творог", 220), I("яйца", 40), I("мука", 20),
                    I(a.Ing, a.G * 0.7), I("сахар", 12)));
            }
            var extraTitles = new List<string>
            {
                "Ленивые вареники классические", "Ленивые вареники со сметаной",
                "Творожный пудинг паровой", "Творожный крем с ягодами",
                "Творожная масса с зеленью", "Творожные шарики с орехами",
                "Вареники с творогом отварные", "Творожное суфле",
                "Запеканка творожно-рисовая", "Запеканка творожно-морковная",
                "Творожный десерт с какао", "Творог взбитый с бананом",
                "Творожные оладьи", "Творожный мусс с ягодами",
                "Творожная запеканка с тыквой", "Творожные кексы",
                "Творожный рулет с ягодами", "Творожное желе",
                "Творожная паста с зеленью", "Творожный смузи с бананом",
                "Творожные пончики", "Творожный чизкейк без выпечки",
                "Творожное печенье треугольники", "Творожная ватрушка",
                "Творожный крем с мёдом", "Творожные конфеты с орехами",
                "Творожный десерт с грушей", "Творожная запеканка с изюмом",
                "Творожный пирог песочный", "Творожные рогалики",
                "Творожная масса с курагой", "Творожный коктейль с ягодами",
                "Творожное мороженое домашнее", "Творожные блинчики",
                "Творожный хворост", "Творожная пасха",
                "Творожные клецки", "Творожный соус к овощам",
                "Творожная намазка на хлеб", "Творожный салат с огурцом",
                "Творожные биточки", "Творожная запеканка с макаронами",
                "Творожный штрудель", "Творожный кляр для овощей"
            };
            foreach (var t in extraTitles)
            {
                var ings = new List<Ingredient>();
                ings.Add(I("творог", 200));
                ings.Add(I("яйца", 30));
                if (t.Contains("рис")) ings.Add(I("рис", 50));
                else if (t.Contains("морков")) ings.Add(I("морковь", 100));
                else if (t.Contains("тыкв")) ings.Add(I("тыква", 150));
                else if (t.Contains("ягод")) ings.Add(I("ягоды", 70));
                else if (t.Contains("банан")) ings.Add(I("банан", 100));
                else if (t.Contains("груш")) ings.Add(I("груша", 100));
                else if (t.Contains("орех")) ings.Add(I("орехи", 20));
                else if (t.Contains("какао")) ings.Add(I("какао", 10));
                else if (t.Contains("зелен") || t.Contains("огурц")) ings.Add(I("зелень", 15));
                else if (t.Contains("кураг") || t.Contains("изюм")) ings.Add(I("изюм", 30));
                else if (t.Contains("макарон")) ings.Add(I("макароны", 60));
                else if (t.Contains("хлеб") || t.Contains("намазк")) ings.Add(I("хлеб", 50));
                else ings.Add(I("мука", 30));
                ings.Add(I("сахар", 12));
                L.Add(Make(t, CookingInstructions.Classic(t), 35, Veg, ings.ToArray()));
            }
        }

        // ========== СУПЫ: ~150 ==========
        private static void BuildSoups(List<Recipe> L)
        {
            var soupBases = new List<SoupBase>
            {
                new SoupBase("Борщ", new[] { "с говядиной", "с курицей", "с фасолью", "с грибами", "постный", "с черносливом", "зелёный", "холодный" }),
                new SoupBase("Щи", new[] { "из свежей капусты", "из квашеной капусты", "с грибами", "зелёные с яйцом", "суточные", "постные" }),
                new SoupBase("Рассольник", new[] { "ленинградский", "с почками", "с рисом", "с перловкой", "постный" }),
                new SoupBase("Солянка", new[] { "сборная мясная", "рыбная", "грибная", "овощная" }),
                new SoupBase("Суп картофельный", new[] { "с крупой", "с грибами", "с фрикадельками", "с фасолью", "с макаронами", "с сыром" }),
                new SoupBase("Суп молочный", new[] { "с макаронами", "с рисом", "с вермишелью", "с крупой", "с тыквой" }),
                new SoupBase("Суп-пюре", new[] { "из тыквы", "из моркови", "из брокколи", "из кабачков", "из картофеля", "из грибов", "из чечевицы", "из гороха" }),
                new SoupBase("Уха", new[] { "классическая", "из семги", "по-фински", "с пшеном" }),
                new SoupBase("Суп гороховый", new[] { "с копчёностями", "постный", "с гренками", "с овощами" }),
                new SoupBase("Суп чечевичный", new[] { "классический", "с томатами", "турецкий", "с овощами" }),
                new SoupBase("Окрошка", new[] { "мясная на квасе", "овощная на кефире", "с курицей", "рыбная" }),
                new SoupBase("Харчо", new[] { "классический", "с курицей", "постный" }),
                new SoupBase("Суп грибной", new[] { "с перловкой", "с вермишелью", "с гречкой", "с картофелем" }),
                new SoupBase("Суп фасолевый", new[] { "с томатом", "с копчёностями", "постный" }),
                new SoupBase("Свекольник", new[] { "холодный", "горячий", "с яйцом" }),
                new SoupBase("Суп рисовый", new[] { "с курицей", "с овощами", "молочный" }),
                new SoupBase("Суп гречневый", new[] { "с грибами", "с курицей", "с овощами" }),
                new SoupBase("Суп овощной", new[] { "классический", "с рисом", "с макаронами", "с фрикадельками" }),
                new SoupBase("Суп перловый", new[] { "с грибами", "с мясом", "постный" }),
                new SoupBase("Суп с клёцками", new[] { "куриный", "мясной", "овощной" }),
                new SoupBase("Крем-суп", new[] { "из шампиньонов", "из сыра", "из курицы", "из томатов", "из шпината", "из авокадо" }),
                new SoupBase("Лагман суп", new[] { "классический", "с бараниной" }),
                new SoupBase("Шурпа", new[] { "из говядины", "из баранины", "с нутом" }),
                new SoupBase("Кулеш", new[] { "с пшеном", "с салом", "постный" }),
                new SoupBase("Суп сырный", new[] { "классический", "с курицей", "с грибами" }),
                new SoupBase("Суп томатный", new[] { "классический", "с рисом", "с базиликом" }),
                new SoupBase("Суп луковый", new[] { "французский", "с сыром", "постный" }),
                new SoupBase("Минестроне", new[] { "классический", "с фасолью" }),
                new SoupBase("Гаспачо", new[] { "классический", "с огурцом" }),
                new SoupBase("Суп с морепродуктами", new[] { "классический", "с креветками", "с кальмаром" }),
                new SoupBase("Суп куриный", new[] { "с лапшой", "с рисом", "с овощами", "с яйцом" }),
                new SoupBase("Суп с тефтелями", new[] { "куриный", "говяжий", "с рисом", "овощной" }),
                new SoupBase("Суп капустный", new[] { "с мясом", "с грибами", "постный" }),
                new SoupBase("Суп морковный", new[] { "пюре", "с рисом", "с имбирём" }),
                new SoupBase("Суп сельдереевый", new[] { "пюре", "с яблоком", "с картофелем" }),
                new SoupBase("Суп рыбный", new[] { "с пшеном", "с рисом", "с овощами" }),
                new SoupBase("Суп из нута", new[] { "классический", "с томатом", "с овощами" }),
                new SoupBase("Суп овсяный", new[] { "молочный", "с овощами", "постный" }),
                new SoupBase("Суп кабачковый", new[] { "пюре", "с сыром", "с рисом" }),
                new SoupBase("Суп свекольный горячий", new[] { "с мясом", "с фасолью", "постный" })
            };
            foreach (var sb in soupBases)
                foreach (var v in sb.Variants)
                {
                    var ings = new List<Ingredient>();
                    bool isMilk = sb.Name.Contains("молочный") || v.Contains("молочный");
                    bool isPuree = sb.Name.Contains("пюре") || sb.Name.Contains("Крем") || v.Contains("пюре");
                    bool isCold = v.Contains("холодный") || sb.Name == "Окрошка" || sb.Name == "Гаспачо";
                    bool meatless = v.Contains("постный") || v.Contains("овощн") || v.Contains("гриб") ||
                                    v.Contains("фасол") || v.Contains("чечевиц") || v.Contains("горох") ||
                                    v.Contains("нут") || isPuree;
                    if (isMilk)
                    {
                        ings.Add(I("молоко", 300));
                        string mainIng = v.Contains("рис") ? "рис" : (v.Contains("тыкв") ? "тыква" : "макароны");
                        ings.Add(I(mainIng, 50));
                        ings.Add(I("сахар", 8));
                        ings.Add(I("масло сливочное", 8));
                    }
                    else if (isPuree)
                    {
                        string mainVeg = "овощная смесь";
                        if (v.Contains("тыкв")) mainVeg = "тыква";
                        else if (v.Contains("морков")) mainVeg = "морковь";
                        else if (v.Contains("картоф")) mainVeg = "картофель";
                        else if (v.Contains("гриб") || v.Contains("шампиньон")) mainVeg = "грибы";
                        else if (v.Contains("чечевиц")) mainVeg = "чечевица";
                        else if (v.Contains("горох")) mainVeg = "горох";
                        else if (v.Contains("томат")) mainVeg = "помидор";
                        else if (v.Contains("шпинат")) mainVeg = "зелень";
                        else if (v.Contains("кабачк")) mainVeg = "овощная смесь";
                        ings.Add(I(mainVeg, 250));
                        ings.Add(I("молоко", 100));
                        ings.Add(I("мука", 12));
                        ings.Add(I("масло сливочное", 10));
                        ings.Add(I("лук", 20));
                        if (v.Contains("сыр")) ings.Add(I("сыр", 50));
                        if (v.Contains("куриц")) ings.Add(I("куриное филе", 120));
                    }
                    else
                    {
                        if (!meatless && !isCold)
                            ings.Add(I(v.Contains("куриц") ? "куриное филе" : "говядина", 120));
                        else if (isCold) ings.Add(I("говядина", 90));
                        if (sb.Name == "Борщ" || sb.Name.Contains("свекольн") || sb.Name.Contains("Свекольник"))
                            ings.Add(I("свекла", 80));
                        if (sb.Name == "Щи" || sb.Name.Contains("капустн")) ings.Add(I("капуста", 150));
                        if (sb.Name == "Борщ") ings.Add(I("капуста", 80));
                        if (sb.Name.Contains("картофель") || sb.Name == "Борщ" || sb.Name == "Щи" ||
                            sb.Name == "Рассольник" || sb.Name == "Окрошка" || sb.Name == "Уха" ||
                            sb.Name.Contains("Шурпа") || sb.Name.Contains("Лагман"))
                            ings.Add(I("картофель", 120));
                        if (sb.Name == "Рассольник" || sb.Name == "Солянка" || sb.Name == "Окрошка")
                            ings.Add(I("огурец консервированный", 50));
                        if (sb.Name.Contains("гриб")) ings.Add(I("грибы", 120));
                        if (sb.Name.Contains("фасол")) ings.Add(I("фасоль консервированная", 90));
                        if (sb.Name.Contains("чечевич")) ings.Add(I("чечевица", 100));
                        if (sb.Name.Contains("горохов")) ings.Add(I("горох", 100));
                        if (sb.Name.Contains("рисов")) ings.Add(I("рис", 50));
                        if (sb.Name.Contains("гречнев")) ings.Add(I("гречка", 50));
                        if (sb.Name.Contains("перлов") || sb.Name.Contains("Кулеш")) ings.Add(I("гречка", 50));
                        if (sb.Name.Contains("нут")) ings.Add(I("нут", 100));
                        if (sb.Name == "Уха" || sb.Name.Contains("рыбн")) ings.Add(I("рыба", 200));
                        if (sb.Name.Contains("морепродукт") || v.Contains("креветк")) ings.Add(I("креветки", 150));
                        if (v.Contains("кальмар")) ings.Add(I("кальмар", 150));
                        if (sb.Name == "Харчо") { ings.Add(I("рис", 50)); ings.Add(I("чеснок", 8)); }
                        if (sb.Name.Contains("сырн")) ings.Add(I("сыр", 60));
                        if (sb.Name.Contains("томатн") || sb.Name == "Гаспачо") ings.Add(I("помидор", 200));
                        if (sb.Name.Contains("луков")) ings.Add(I("лук", 150));
                        if (sb.Name.Contains("клёцк") || sb.Name.Contains("тефтел")) ings.Add(I("фарш", 120));
                        if (sb.Name.Contains("сельдере")) ings.Add(I("овощная смесь", 150));
                        if (sb.Name.Contains("овсян")) ings.Add(I("овсяные хлопья", 50));
                        if (sb.Name.Contains("Минестроне")) { ings.Add(I("макароны", 40)); ings.Add(I("фасоль консервированная", 80)); }
                        ings.Add(I("морковь", 40));
                        ings.Add(I("лук", 30));
                        if (!isCold) ings.Add(I("томатная паста", 12));
                        ings.Add(I("масло подсолнечное", 10));
                        if (isCold) { ings.Add(I("яйца", 40)); ings.Add(I("кефир", 150)); }
                    }
                    int min = isMilk ? 25 : (isPuree ? 35 : (isCold ? 30 : 70));
                    DietType[] diets = (meatless && !isCold) ? Vegan : null;
                    L.Add(Make(sb.Name + " " + v,
                        CookingInstructions.Soup(isMilk, isPuree, isCold, meatless),
                        min, diets, ings.ToArray()));
                }
        }

        // ========== МЯСО: 7×9×5 + 150 = 465 ==========
        private static void BuildMeat(List<Recipe> L)
        {
            var meats = new List<MeatInfo>
            {
                new MeatInfo("курицей", "куриное филе", 180),
                new MeatInfo("говядиной", "говядина", 180),
                new MeatInfo("свининой", "свинина", 170),
                new MeatInfo("индейкой", "куриное филе", 180),
                new MeatInfo("фаршем", "фарш", 180),
                new MeatInfo("бараниной", "баранина", 170),
                new MeatInfo("печенью", "печень", 180)
            };
            var garnishes = new List<MeatInfo>
            {
                new MeatInfo("гречкой", "гречка", 70),
                new MeatInfo("рисом", "рис", 75),
                new MeatInfo("картофельным пюре", "картофель", 220),
                new MeatInfo("макаронами", "макароны", 80),
                new MeatInfo("тушёной капустой", "капуста", 200),
                new MeatInfo("овощами", "овощная смесь", 200),
                new MeatInfo("перловкой", "гречка", 70),
                new MeatInfo("булгуром", "гречка", 70),
                new MeatInfo("чечевицей", "чечевица", 80)
            };
            var methods = new List<CookMethod>
            {
                new CookMethod("Тушёная", 55, false, 12),
                new CookMethod("Запечённая", 55, false, 12),
                new CookMethod("Отварная", 45, false, 8),
                new CookMethod("Жареная", 30, false, 15),
                new CookMethod("На пару", 35, false, 5)
            };
            foreach (var m in meats)
                foreach (var g in garnishes)
                    foreach (var meth in methods)
                    {
                        var ings = new List<Ingredient>();
                        ings.Add(I(m.Ing, m.G));
                        ings.Add(I(g.Ing, g.G));
                        ings.Add(I("лук", 30));
                        ings.Add(I("масло подсолнечное", meth.Oil));
                        if (meth.Name == "Тушёная") ings.Add(I("томатная паста", 12));
                        if (g.Ing == "картофель") ings.Add(I("молоко", 40));
                        string meatWord = m.Name == "фаршем" ? "котлеты" : m.Name;
                        DietType[] diets = m.Ing == "куриное филе" ? Halal : null;
                        L.Add(Make(meth.Name + " " + meatWord + " с " + g.Name,
                            CookingInstructions.Meat(g.Name, meth.Name),
                            meth.Minutes, diets, ings.ToArray()));
                    }
            var classics = new List<string>
            {
                "Плов с курицей", "Плов с говядиной", "Плов с бараниной", "Плов по-узбекски",
                "Гуляш из говядины", "Гуляш из свинины", "Гуляш из курицы", "Гуляш из индейки",
                "Бефстроганов классический", "Бефстроганов с грибами", "Бефстроганов из печени",
                "Жаркое по-домашнему", "Жаркое в горшочках", "Жаркое с грибами",
                "Азу по-татарски", "Азу с солёными огурцами",
                "Голубцы с мясом и рисом", "Голубцы ленивые", "Голубцы в томате",
                "Тефтели в томатном соусе", "Тефтели в сметанном соусе", "Тефтели с рисом",
                "Котлеты домашние", "Котлеты по-киевски", "Котлеты московские", "Котлеты рыбные с мясом",
                "Биточки паровые", "Биточки в сметане", "Биточки говяжьи",
                "Зразы с яйцом", "Зразы с грибами", "Зразы картофельные с мясом",
                "Печень по-строгановски", "Печень жареная с луком", "Печень в сметане",
                "Макароны по-флотски", "Макаронник с мясом",
                "Лазанья классическая", "Лазанья с овощами", "Лазанья с курицей",
                "Перец фаршированный мясом", "Кабачки фаршированные мясом", "Помидоры фаршированные",
                "Картофельная запеканка с мясом", "Рагу мясное с овощами", "Рагу с грибами",
                "Шашлык из свинины", "Шашлык из курицы", "Шашлык из баранины",
                "Люля-кебаб", "Купаты", "Эскалоп", "Ромштекс", "Антрекот",
                "Бифштекс с яйцом", "Шницель свиной", "Шницель куриный",
                "Отбивные свиные", "Отбивные куриные", "Отбивные говяжьи",
                "Рулет мясной с яйцом", "Рулет с грибами",
                "Свинина по-французски", "Мясо по-французски", "Мясо по-капитански",
                "Курица в сметане", "Курица в сливках", "Курица с грибами", "Курица с ананасом",
                "Чахохбили", "Сациви", "Цыплёнок табака", "Курица по-грузински",
                "Куриные крылышки запечённые", "Куриные бёдра с картофелем", "Куриные ножки в медовом соусе",
                "Индейка тушёная", "Индейка запечённая", "Индейка в сливках",
                "Фрикадельки в соусе", "Кнели мясные", "Суфле мясное", "Пудинг мясной",
                "Оладьи из печени", "Печёночный паштет", "Печёночный торт",
                "Студень говяжий", "Холодец", "Буженина", "Рулька запечённая",
                "Свинина с ананасами", "Мясо в кисло-сладком соусе", "Мясо по-китайски",
                "Поджарка из свинины", "Поджарка из говядины",
                "Свинина с капустой", "Баранина с овощами", "Баранина с нутом",
                "Лагман", "Бешбармак", "Манты", "Пельмени домашние", "Хинкали",
                "Чебуреки", "Беляши", "Пирожки с мясом", "Самса", "Эчпочмак",
                "Шаурма домашняя", "Бургер домашний", "Кебаб",
                "Мясо в горшочке с сыром", "Свинина в фольге", "Говядина в вине",
                "Курица терияки", "Курица карри", "Курица в кефире",
                "Свинина в горчице", "Говядина с черносливом", "Баранина с курагой",
                "Мясной хлеб", "Мясные маффины", "Митлоф",
                "Котлеты рубленые", "Котлеты из индейки", "Котлеты диетические",
                "Тефтели детские", "Ёжики с рисом", "Гнезда с яйцом",
                "Мясо с фасолью", "Мясо с чечевицей", "Мясо с булгуром",
                "Плов с индейкой", "Плов диетический", "Ризотто с курицей",
                "Паста болоньезе", "Паста карбонара", "Паста с фрикадельками",
                "Гречка по-купечески", "Рис с мясом в духовке", "Капуста с фаршем",
                "Кабачки с фаршем запечённые", "Баклажаны с мясом",
                "Мясо с айвой", "Мясо с грибами в сметане",
                "Печень с яблоками", "Печень в беконе", "Сердечки тушёные",
                "Желудки тушёные", "Язык отварной", "Язык в соусе",
                "Кролик тушёный", "Кролик в сметане",
                "Утка запечённая", "Утка с яблоками", "Гусь с капустой",
                "Курица целиком запечённая", "Курица на соли", "Курица в рукаве",
                "Мясо по-монастырски", "Мясо по-албански", "Мясо с сыром и помидором",
                "Свинина с грибами", "Свинина с фасолью", "Говядина с овощами",
                "Азу из индейки", "Гуляш из печени", "Поджарка из индейки"
            };
            foreach (var c in classics)
            {
                var ings = new List<Ingredient>();
                bool chicken = c.Contains("куриц") || c.Contains("Цыпл") || c.Contains("индейк") ||
                               c.Contains("Чахохбили") || c.Contains("терияки") || c.Contains("карри");
                bool pork = c.Contains("свинин") || c.Contains("Шницель свиной") || c.Contains("Отбивные свиные") ||
                            c.Contains("Буженина") || c.Contains("Купаты") || c.Contains("Рулька");
                bool liver = c.Contains("Печен") || c.Contains("паштет") || c.Contains("Сердечк") || c.Contains("Желудк");
                string mainMeat = liver ? "печень" : (chicken ? "куриное филе" : (pork ? "свинина" : "говядина"));
                ings.Add(I(mainMeat, 170));
                if (c.Contains("Плов") || c.Contains("Тефтели") || c.Contains("Голубц") ||
                    c.Contains("Хинкали") || c.Contains("Ёжики") || c.Contains("Ризотто"))
                    ings.Add(I("рис", 70));
                if (c.Contains("картофел") || c.Contains("Жаркое") || c.Contains("Азу") || c.Contains("Рагу"))
                    ings.Add(I("картофель", 180));
                if (c.Contains("Макарон") || c.Contains("Лазань") || c.Contains("Лагман") ||
                    c.Contains("Бешбармак") || c.Contains("Паста"))
                    ings.Add(I("макароны", 80));
                if (c.Contains("Голубц") || c.Contains("капуст")) ings.Add(I("капуста", 150));
                if (c.Contains("Перец") || c.Contains("Кабачк") || c.Contains("Баклажан") || c.Contains("Помидор"))
                    ings.Add(I("овощная смесь", 150));
                if (c.Contains("фасол")) ings.Add(I("фасоль консервированная", 100));
                if (c.Contains("чечевиц")) ings.Add(I("чечевица", 80));
                if (c.Contains("булгур") || c.Contains("перлов")) ings.Add(I("гречка", 70));
                if (c.Contains("нут")) ings.Add(I("нут", 80));
                if (c.Contains("гриб")) ings.Add(I("грибы", 100));
                if (c.Contains("сметан") || c.Contains("сливк") || c.Contains("кефир")) ings.Add(I("сметана", 40));
                if (c.Contains("сыр")) ings.Add(I("сыр", 40));
                if (c.Contains("яблок")) ings.Add(I("яблоко", 100));
                if (c.Contains("чернослив")) ings.Add(I("изюм", 30));
                if (c.Contains("кураг")) ings.Add(I("изюм", 30));
                if (c.Contains("ананас")) ings.Add(I("яблоко", 100));
                if (c.Contains("Бургер") || c.Contains("Шаурма") || c.Contains("Пирожки") ||
                    c.Contains("Чебурек") || c.Contains("Беляш") || c.Contains("Самса") ||
                    c.Contains("Эчпочмак") || c.Contains("Манты") || c.Contains("Пельмен") ||
                    c.Contains("хлеб") || c.Contains("маффины"))
                    ings.Add(I("мука", 80));
                if (c.Contains("яйц") || c.Contains("Гнезд") || c.Contains("кляр")) ings.Add(I("яйца", 50));
                ings.Add(I("лук", 35));
                ings.Add(I("масло подсолнечное", 12));
                if (!c.Contains("паров") && !c.Contains("Студень") && !c.Contains("Холодец") &&
                    !c.Contains("терияки") && !c.Contains("карри") && !liver)
                    ings.Add(I("томатная паста", 10));
                DietType[] diets = chicken ? Halal : null;
                L.Add(Make(c, CookingInstructions.Classic(c), 55, diets, ings.ToArray()));
            }
        }

        // ========== РЫБА: 14×6 + 50 = 134 ==========
        private static void BuildFish(List<Recipe> L)
        {
            var fishTypes = new List<string>
            {
                "треска", "минтай", "хек", "форель", "скумбрия", "семга", "судак",
                "окунь морской", "тилапия", "кета", "горбуша", "камбала", "сайра", "щука"
            };
            var cookMethods = new List<CookMethod>
            {
                new CookMethod("жареная", 20, true, 15),
                new CookMethod("запечённая", 30, false, 10),
                new CookMethod("отварная", 20, false, 5),
                new CookMethod("на пару", 20, false, 5),
                new CookMethod("тушёная в томате", 35, true, 12),
                new CookMethod("в кляре", 25, true, 20)
            };
            foreach (var f in fishTypes)
                foreach (var m in cookMethods)
                {
                    var ings = new List<Ingredient>();
                    ings.Add(I("рыба", 200));
                    ings.Add(I("масло подсолнечное", m.Oil));
                    if (m.UseFlour) ings.Add(I("мука", 12));
                    if (m.Name == "в кляре") ings.Add(I("яйца", 30));
                    if (m.Name.Contains("томате"))
                    {
                        ings.Add(I("лук", 30));
                        ings.Add(I("морковь", 40));
                        ings.Add(I("томатная паста", 20));
                    }
                    string title = char.ToUpper(f[0]) + f.Substring(1) + " " + m.Name;
                    L.Add(Make(title, CookingInstructions.Fish(m.Name), m.Minutes, HighP, ings.ToArray()));
                }
            var fishDishes = new List<string>
            {
                "Рыба по-русски с картофелем", "Рыба под маринадом", "Рыба в сметанном соусе",
                "Рыба с овощами в фольге", "Рыбные котлеты", "Рыбные биточки",
                "Рыбные тефтели", "Рыбное суфле", "Рыбные зразы", "Рыбный рулет",
                "Тельное из рыбы", "Рыба по-польски", "Рыба по-московски",
                "Рыба по-ленинградски", "Солянка рыбная на сковороде",
                "Рыбная запеканка с картофелем", "Рыбный паштет", "Рыбные фрикадельки",
                "Рыба фаршированная", "Рыба в сливках", "Рыба с сыром",
                "Рыба по-гречески", "Рыба с лимоном и травами", "Рыба в горчичном соусе",
                "Креветки отварные", "Креветки в сливочном соусе", "Креветки с рисом",
                "Креветки в чесночном масле", "Креветки темпура",
                "Кальмары в сметане", "Кальмары отварные", "Кальмары жареные",
                "Мидии в сливках", "Мидии в томате",
                "Рыбные оладьи", "Рыбный шницель", "Рыба в сухарях",
                "Рыба с грибами", "Рыба с капустой", "Рыба с фасолью",
                "Рыбный пирог", "Рыбные пельмени", "Рыбная солянка",
                "Рыба на гриле", "Рыба в соли", "Рыба по-сибирски",
                "Сельдь под шубой тёплая", "Скумбрия в фольге",
                "Рыбный стейк", "Рыбное филе в панировке"
            };
            foreach (var d in fishDishes)
            {
                var ings = new List<Ingredient>();
                if (d.Contains("Креветк")) ings.Add(I("креветки", 200));
                else if (d.Contains("Кальмар")) ings.Add(I("кальмар", 200));
                else ings.Add(I("рыба", 190));
                if (d.Contains("картофел")) ings.Add(I("картофель", 180));
                if (d.Contains("рис")) ings.Add(I("рис", 70));
                if (d.Contains("сметан") || d.Contains("сливк") || d.Contains("польски"))
                    ings.Add(I("сметана", 40));
                if (d.Contains("сыр")) ings.Add(I("сыр", 40));
                if (d.Contains("гриб")) ings.Add(I("грибы", 100));
                if (d.Contains("капуст")) ings.Add(I("капуста", 150));
                if (d.Contains("фасол")) ings.Add(I("фасоль консервированная", 100));
                if (d.Contains("кляр") || d.Contains("котлет") || d.Contains("биточк") ||
                    d.Contains("оладь") || d.Contains("панировк") || d.Contains("темпура"))
                {
                    ings.Add(I("мука", 25));
                    ings.Add(I("яйца", 30));
                }
                if (d.Contains("пирог") || d.Contains("пельмен")) ings.Add(I("мука", 80));
                if (d.Contains("маринад"))
                {
                    ings.Add(I("морковь", 60));
                    ings.Add(I("лук", 40));
                    ings.Add(I("томатная паста", 20));
                }
                if (d.Contains("лимон")) ings.Add(I("лимон", 30));
                ings.Add(I("лук", 25));
                ings.Add(I("масло подсолнечное", 12));
                L.Add(Make(d, CookingInstructions.Classic(d), 35, HighP, ings.ToArray()));
            }
        }

        // ========== ГАРНИРЫ: 16×6-2 + 130 = 224 ==========
        private static void BuildGarnish(List<Recipe> L)
        {
            var vegBases = new List<MeatInfo>
            {
                new MeatInfo("Картофель", "картофель", 280),
                new MeatInfo("Капуста", "капуста", 280),
                new MeatInfo("Морковь", "морковь", 250),
                new MeatInfo("Свекла", "свекла", 250),
                new MeatInfo("Кабачки", "овощная смесь", 280),
                new MeatInfo("Тыква", "тыква", 280),
                new MeatInfo("Грибы", "грибы", 250),
                new MeatInfo("Цветная капуста", "овощная смесь", 280),
                new MeatInfo("Баклажаны", "овощная смесь", 280),
                new MeatInfo("Перец", "перец", 250),
                new MeatInfo("Брокколи", "овощная смесь", 250),
                new MeatInfo("Фасоль стручковая", "фасоль стручковая", 250),
                new MeatInfo("Лук", "лук", 250),
                new MeatInfo("Помидоры", "помидор", 250),
                new MeatInfo("Кукуруза", "кукуруза консервированная", 250),
                new MeatInfo("Шпинат", "зелень", 200)
            };
            var vegMethods = new List<CookMethod>
            {
                new CookMethod("отварной", 25, false, 8),
                new CookMethod("тушёный", 35, false, 12),
                new CookMethod("жареный", 20, false, 15),
                new CookMethod("запечённый", 40, false, 12),
                new CookMethod("в сметанном соусе", 30, false, 10),
                new CookMethod("пюре", 30, false, 10)
            };
            foreach (var v in vegBases)
                foreach (var m in vegMethods)
                {
                    if ((v.Name == "Грибы" || v.Name == "Шпинат") && m.Name == "пюре") continue;
                    var ings = new List<Ingredient>();
                    ings.Add(I(v.Ing, v.G));
                    ings.Add(I("масло подсолнечное", m.Oil));
                    if (m.Name == "в сметанном соусе") { ings.Add(I("сметана", 40)); ings.Add(I("мука", 8)); }
                    if (m.Name == "пюре") { ings.Add(I("молоко", 50)); ings.Add(I("масло сливочное", 10)); }
                    if (m.Name == "тушёный") ings.Add(I("лук", 25));
                    L.Add(Make(v.Name + " " + m.Name,
                        CookingInstructions.Vegetable(v.Name, m.Name), m.Minutes, Vegan, ings.ToArray()));
                }
            var garnishExtra = new List<string>
            {
                "Рис отварной рассыпчатый", "Рис припущенный с томатом", "Рис с овощами",
                "Рис с шафраном", "Рис с зелёным горошком", "Рис по-мексикански",
                "Гречка рассыпчатая", "Гречка с луком", "Гречка с грибами", "Гречка с морковью",
                "Макароны отварные с маслом", "Макароны с сыром", "Макароны с томатом",
                "Макароны с овощами", "Макароны запечённые с яйцом", "Макароны с чесноком",
                "Перловка с луком", "Перловка с грибами", "Пшено отварное", "Пшено с тыквой",
                "Кускус с овощами", "Кускус с зеленью", "Булгур отварной", "Булгур с томатом",
                "Чечевица отварная", "Чечевица с луком", "Чечевица с морковью",
                "Нут отварной", "Нут с томатом", "Нут жареный",
                "Фасоль отварная", "Фасоль в томате", "Фасоль с луком",
                "Горох отварной", "Гороховое пюре", "Фасолевое пюре",
                "Рагу овощное", "Рагу с кабачками", "Рагу с фасолью",
                "Овощи на гриле", "Овощи в фольге", "Овощное ассорти запечённое",
                "Овощи в сливках", "Овощи с сыром",
                "Картофельные драники", "Картофельные зразы", "Картофельные крокеты",
                "Картофель по-деревенски", "Картофель фри домашний", "Картофель дольками",
                "Картофель hasselback", "Картофель в мундире", "Картофель гратен",
                "Картофельное пюре с зеленью", "Картофельное пюре с сыром",
                "Картофельное пюре с чесноком", "Картофельные ньокки",
                "Капустные котлеты", "Морковные котлеты", "Свекольные котлеты",
                "Кабачковые оладьи", "Тыквенные оладьи", "Грибы в сметане",
                "Грибы жареные с луком", "Грибы запечённые с сыром",
                "Икра кабачковая", "Икра баклажанная", "Икра грибная", "Икра свекольная",
                "Солянка овощная", "Голубцы овощные", "Перец фаршированный овощами",
                "Кабачки фаршированные овощами", "Запеканка овощная",
                "Запеканка капустная", "Запеканка морковная", "Пудинг овощной",
                "Овощи в кляре", "Луковые кольца", "Чипсы овощные",
                "Кабачки на гриле", "Баклажаны с чесноком", "Баклажаны по-грузински",
                "Тыква с мёдом", "Тыква запечённая с орехами",
                "Свекла с орехами", "Свекла в бальзамике",
                "Морковь по-корейски домашняя", "Морковь глазированная",
                "Капуста тушёная с томатом", "Капуста жареная",
                "Брюссельская капуста запечённая", "Спаржа на пару",
                "Кукуруза отварная", "Кукуруза с маслом и зеленью",
                "Грибы маринованные быстрые", "Шампиньоны фаршированные",
                "Овощной шашлык", "Рататуй", "Аджапсандал",
                "Лобио из фасоли", "Чакапули овощной", "Пхали из свеклы",
                "Хумус классический", "Бабагануш", "Мутабаль",
                "Картофель с розмарином", "Батат запечённый",
                "Репа тушёная", "Топинамбур жареный",
                "Овощные котлеты ассорти", "Овощной рулет",
                "Зелёная фасоль с чесноком", "Горошек с морковью",
                "Овощи в соевом соусе", "Овощная запеканка с сыром",
                "Картофельные чипсы домашние", "Свекольные чипсы",
                "Морковные чипсы", "Кабачковые чипсы",
                "Грибной жульен", "Грибы по-французски",
                "Капуста по-провански", "Тыквенное пюре",
                "Морковное пюре", "Свекольное пюре",
                "Овощное карри", "Дал из чечевицы"
            };
            foreach (var g in garnishExtra)
            {
                var ings = new List<Ingredient>();
                if (g.Contains("Рис")) ings.Add(I("рис", 85));
                else if (g.Contains("Греч")) ings.Add(I("гречка", 80));
                else if (g.Contains("Макарон") || g.Contains("ньокки")) ings.Add(I("макароны", 90));
                else if (g.Contains("Перлов") || g.Contains("Пшен") || g.Contains("Булгур") || g.Contains("Кускус"))
                    ings.Add(I("гречка", 80));
                else if (g.Contains("Чечевиц") || g.Contains("Дал")) ings.Add(I("чечевица", 100));
                else if (g.Contains("Нут") || g.Contains("Хумус")) ings.Add(I("нут", 100));
                else if (g.Contains("Фасол") || g.Contains("Лобио")) ings.Add(I("фасоль", 100));
                else if (g.Contains("Горох") || g.Contains("Горош")) ings.Add(I("горошек консервированный", 100));
                else if (g.Contains("Картоф") || g.Contains("драник") || g.Contains("Батат")) ings.Add(I("картофель", 280));
                else if (g.Contains("Капуст")) ings.Add(I("капуста", 250));
                else if (g.Contains("Морков")) ings.Add(I("морковь", 250));
                else if (g.Contains("Свекол") || g.Contains("свекол") || g.Contains("Пхали")) ings.Add(I("свекла", 250));
                else if (g.Contains("Кабачк") || g.Contains("кабачк") || g.Contains("Бабагануш") || g.Contains("Мутабаль"))
                    ings.Add(I("овощная смесь", 250));
                else if (g.Contains("Тыкв") || g.Contains("тыкв")) ings.Add(I("тыква", 250));
                else if (g.Contains("Гриб") || g.Contains("гриб") || g.Contains("Шампиньон") || g.Contains("жульен"))
                    ings.Add(I("грибы", 250));
                else if (g.Contains("Перец")) ings.Add(I("перец", 200));
                else if (g.Contains("Кукуруз")) ings.Add(I("кукуруза консервированная", 250));
                else if (g.Contains("Спарж")) ings.Add(I("овощная смесь", 200));
                else ings.Add(I("овощная смесь", 280));
                if (g.Contains("сыр") || g.Contains("жульен") || g.Contains("гратен")) ings.Add(I("сыр", 30));
                if (g.Contains("сметан") || g.Contains("сливк")) ings.Add(I("сметана", 35));
                if (g.Contains("томат")) ings.Add(I("томатная паста", 15));
                if (g.Contains("яйц") || g.Contains("кляр") || g.Contains("драник") || g.Contains("котлет") ||
                    g.Contains("крокет") || g.Contains("оладь"))
                {
                    ings.Add(I("яйца", 30));
                    ings.Add(I("мука", 20));
                }
                if (g.Contains("пюре")) ings.Add(I("молоко", 50));
                if (g.Contains("орех")) ings.Add(I("орехи", 20));
                if (g.Contains("мёд")) ings.Add(I("мёд", 15));
                if (g.Contains("чеснок")) ings.Add(I("чеснок", 8));
                ings.Add(I("лук", 25));
                ings.Add(I("масло подсолнечное", 12));
                L.Add(Make(g, CookingInstructions.Classic(g), 30, Vegan, ings.ToArray()));
            }
        }

        // ========== САЛАТЫ: 16×8 + 100 = 228 ==========
        private static void BuildSalads(List<Recipe> L)
        {
            var saladBases = new List<MeatInfo>
            {
                new MeatInfo("из свежих огурцов", "огурец", 200),
                new MeatInfo("из свежих помидоров", "помидор", 200),
                new MeatInfo("из огурцов и помидоров", "огурец", 120),
                new MeatInfo("из белокочанной капусты", "капуста", 200),
                new MeatInfo("из моркови", "морковь", 200),
                new MeatInfo("из свеклы", "свекла", 200),
                new MeatInfo("из редиса", "огурец", 180),
                new MeatInfo("из цветной капусты", "овощная смесь", 200),
                new MeatInfo("картофельный", "картофель", 180),
                new MeatInfo("из зелени", "зелень", 80),
                new MeatInfo("из пекинской капусты", "капуста", 200),
                new MeatInfo("из кабачков", "овощная смесь", 200),
                new MeatInfo("из тыквы", "тыква", 200),
                new MeatInfo("из фасоли", "фасоль консервированная", 180),
                new MeatInfo("из кукурузы", "кукуруза консервированная", 180),
                new MeatInfo("из грибов", "грибы", 180)
            };
            var dressings = new List<MeatInfo>
            {
                new MeatInfo("с растительным маслом", "масло подсолнечное", 12),
                new MeatInfo("со сметаной", "сметана", 30),
                new MeatInfo("с оливковым маслом", "масло оливковое", 12),
                new MeatInfo("с сыром", "сыр", 40),
                new MeatInfo("с яйцом", "яйца", 50),
                new MeatInfo("с орехами", "орехи", 20),
                new MeatInfo("с йогуртом", "йогурт", 40),
                new MeatInfo("с чесноком", "чеснок", 6)
            };
            foreach (var s in saladBases)
                foreach (var d in dressings)
                {
                    var ings = new List<Ingredient>();
                    ings.Add(I(s.Ing, s.G));
                    ings.Add(I(d.Ing, d.G));
                    if (s.Name.Contains("огурцов и помидоров")) ings.Add(I("помидор", 120));
                    if (s.Name.Contains("моркови")) ings.Add(I("яблоко", 80));
                    if (s.Name.Contains("свеклы")) ings.Add(I("чеснок", 5));
                    ings.Add(I("зелень", 10));
                    bool isVeg = d.Ing == "сметана" || d.Ing == "сыр" || d.Ing == "яйца" || d.Ing == "йогурт";
                    DietType[] diets = isVeg ? Veg : Vegan;
                    L.Add(Make("Салат " + s.Name + " " + d.Name,
                        CookingInstructions.Salad(s.Name, d.Name), 15, diets, ings.ToArray()));
                }
            var classicSalads = new List<string>
            {
                "Винегрет овощной", "Винегрет с сельдью", "Винегрет с грибами", "Винегрет с фасолью",
                "Салат столичный", "Салат оливье", "Салат мимоза", "Салат оливье с курицей",
                "Салат витаминный", "Салат летний", "Салат весенний", "Салат осенний",
                "Салат с курицей и ананасом", "Салат с курицей и грибами", "Салат с курицей и сыром",
                "Салат с тунцом", "Салат с крабовыми палочками", "Салат с селёдкой",
                "Салат цезарь", "Салат цезарь с креветками", "Салат греческий",
                "Салат с нутом", "Салат с фасолью", "Салат с чечевицей", "Салат табуле",
                "Салат хумус", "Салат с авокадо", "Салат с креветками", "Салат с кальмарами",
                "Салат морковка по-корейски", "Салат капуста по-корейски",
                "Салат свекла с чесноком", "Салат редька с маслом", "Салат с гранатом",
                "Салат с яблоком и сельдереем", "Салат с грушей и сыром",
                "Салат тёплый с говядиной", "Салат с печенью", "Салат с языком",
                "Салат с ветчиной", "Салат с колбасой", "Салат с беконом",
                "Салат грибной", "Салат с шампиньонами", "Салат с сухариками",
                "Салат с кукурузой", "Салат с зелёным горошком",
                "Салат нежность", "Салат мужской", "Салат дамский", "Салат обжорка",
                "Салат праздничный", "Салат новогодний", "Салат гранатовый браслет",
                "Салат слоёный с рыбой", "Салат слоёный с курицей",
                "Салат с рисом и рыбой", "Салат с макаронами",
                "Салат с фасолью и сухариками", "Салат с яйцом и сыром",
                "Салат с огурцом и кальмаром", "Салат помидоры с сыром",
                "Салат кабачки по-корейски", "Салат баклажаны с орехами",
                "Салат тыква с яблоком", "Салат морковь с чесноком",
                "Салат капуста с клюквой", "Салат руккола с помидорами",
                "Салат коул слоу", "Салат вальдорф", "Салат нисуаз",
                "Салат панцанелла", "Салат капрезе", "Салат фунчоза",
                "Салат с киноа", "Салат с булгуром", "Салат с кускусом",
                "Салат шуба классическая", "Салат рафаэлло", "Салат тиффани",
                "Салат подсолнух", "Салат ёлочка", "Салат снежинка",
                "Салат с апельсинами", "Салат с грейпфрутом",
                "Салат морковный с изюмом", "Салат свекольный с черносливом",
                "Салат капустный с яблоком", "Салат огуречный с кунжутом",
                "Салат томатный с базиликом", "Салат с фетой",
                "Салат с моцареллой", "Салат с брынзой",
                "Салат с ростками", "Салат с пророщенной пшеницей",
                "Салат детокс", "Салат фитнес", "Салат белковый",
                "Салат с тофу", "Салат с эдамаме", "Салат с сейтаном",
                "Салат зимний", "Салат деревенский", "Салат купеческий",
                "Салат боярский", "Салат генеральский", "Салат адмирал"
            };
            foreach (var s in classicSalads)
            {
                var ings = new List<Ingredient>();
                if (s.Contains("Винегрет"))
                {
                    ings.Add(I("картофель", 100));
                    ings.Add(I("свекла", 100));
                    ings.Add(I("морковь", 50));
                    ings.Add(I("огурец консервированный", 50));
                }
                else if (s.Contains("оливье") || s.Contains("столичный") || s.Contains("мимоза") ||
                         s.Contains("шуба") || s.Contains("рафаэлло") || s.Contains("гранатовый"))
                {
                    ings.Add(I("картофель", 100));
                    ings.Add(I("морковь", 50));
                    ings.Add(I("яйца", 60));
                    ings.Add(I("куриное филе", 100));
                }
                else if (s.Contains("цезарь") || s.Contains("панцанелла"))
                {
                    ings.Add(I("куриное филе", 120));
                    ings.Add(I("сыр", 30));
                    ings.Add(I("хлеб", 30));
                }
                else if (s.Contains("греческий") || s.Contains("капрезе") || s.Contains("фетой") ||
                         s.Contains("моцарелл") || s.Contains("брынзой"))
                {
                    ings.Add(I("огурец", 100));
                    ings.Add(I("помидор", 100));
                    ings.Add(I("сыр", 50));
                }
                else if (s.Contains("нут")) ings.Add(I("нут", 120));
                else if (s.Contains("фасол")) ings.Add(I("фасоль консервированная", 120));
                else if (s.Contains("чечевиц")) ings.Add(I("чечевица", 120));
                else if (s.Contains("киноа") || s.Contains("булгур") || s.Contains("кускус") || s.Contains("табуле"))
                    ings.Add(I("гречка", 100));
                else if (s.Contains("тунец") || s.Contains("рыб") || s.Contains("селёдк") || s.Contains("нисуаз"))
                    ings.Add(I("рыба", 120));
                else if (s.Contains("креветк")) ings.Add(I("креветки", 120));
                else if (s.Contains("кальмар")) ings.Add(I("кальмар", 120));
                else if (s.Contains("курин") || s.Contains("куриц")) ings.Add(I("куриное филе", 120));
                else if (s.Contains("говядин") || s.Contains("печен") || s.Contains("язык") ||
                         s.Contains("ветчин") || s.Contains("колбас") || s.Contains("беконом"))
                    ings.Add(I("говядина", 120));
                else if (s.Contains("морков")) ings.Add(I("морковь", 200));
                else if (s.Contains("капуст") || s.Contains("коул")) ings.Add(I("капуста", 200));
                else if (s.Contains("свекл") || s.Contains("свекол")) ings.Add(I("свекла", 200));
                else if (s.Contains("тыкв")) ings.Add(I("тыква", 180));
                else if (s.Contains("баклажан") || s.Contains("кабачк")) ings.Add(I("овощная смесь", 200));
                else if (s.Contains("шампиньон") || s.Contains("грибной")) ings.Add(I("грибы", 150));
                else if (s.Contains("кукуруз")) ings.Add(I("кукуруза консервированная", 150));
                else if (s.Contains("горош")) ings.Add(I("горошек консервированный", 150));
                else if (s.Contains("апельсин") || s.Contains("грейпфрут")) ings.Add(I("апельсин", 150));
                else
                {
                    ings.Add(I("огурец", 100));
                    ings.Add(I("помидор", 100));
                }
                if (s.Contains("сыр")) ings.Add(I("сыр", 40));
                if (s.Contains("яйц")) ings.Add(I("яйца", 50));
                if (s.Contains("орех")) ings.Add(I("орехи", 20));
                if (s.Contains("яблок") || s.Contains("вальдорф")) ings.Add(I("яблоко", 80));
                if (s.Contains("груш")) ings.Add(I("груша", 80));
                if (s.Contains("сухарик") || s.Contains("хлеб")) ings.Add(I("хлеб", 30));
                if (s.Contains("чеснок")) ings.Add(I("чеснок", 5));
                if (s.Contains("клюкв") || s.Contains("гранат")) ings.Add(I("ягоды", 40));
                if (s.Contains("изюм") || s.Contains("чернослив")) ings.Add(I("изюм", 25));
                if (s.Contains("авокадо")) ings.Add(I("овощная смесь", 100));
                if (s.Contains("макарон") || s.Contains("фунчоза")) ings.Add(I("макароны", 60));
                if (s.Contains("рис")) ings.Add(I("рис", 60));
                ings.Add(I("масло оливковое", 12));
                ings.Add(I("зелень", 10));
                L.Add(Make(s, CookingInstructions.Salad("Основа", "заправка"), 20, null, ings.ToArray()));
            }
        }

        // ========== ВЫПЕЧКА: 9×18 = 162 ==========
        private static void BuildBakery(List<Recipe> L)
        {
            var fillings = new List<FillingInfo>
            {
                new FillingInfo("с творогом", "творог", 120),
                new FillingInfo("с яблоками", "яблоко", 150),
                new FillingInfo("с бананом", "банан", 120),
                new FillingInfo("с ягодами", "ягоды", 100),
                new FillingInfo("с изюмом", "изюм", 40),
                new FillingInfo("с мёдом", "мёд", 30),
                new FillingInfo("с орехами", "орехи", 30),
                new FillingInfo("с какао", "какао", 15),
                new FillingInfo("с тыквой", "тыква", 150),
                new FillingInfo("с маком", "сахар", 30),
                new FillingInfo("с грушей", "груша", 150),
                new FillingInfo("с курагой", "изюм", 40),
                new FillingInfo("с черносливом", "изюм", 40),
                new FillingInfo("с лимоном", "лимон", 50),
                new FillingInfo("с корицей", "сахар", 25),
                new FillingInfo("с морковью", "морковь", 120),
                new FillingInfo("с вишней", "ягоды", 100),
                new FillingInfo("натуральные", "", 0)
            };
            var doughTypes = new List<DoughInfo>
            {
                new DoughInfo("Блинчики", 60, 120, 40, 30, 12),
                new DoughInfo("Оладьи", 90, 150, 30, 25, 15),
                new DoughInfo("Пирог", 120, 60, 60, 50, 15),
                new DoughInfo("Кекс", 130, 50, 80, 55, 20),
                new DoughInfo("Запеканка", 40, 150, 40, 45, 8),
                new DoughInfo("Панкейки", 80, 130, 50, 25, 12),
                new DoughInfo("Вафли", 100, 120, 60, 20, 20),
                new DoughInfo("Маффины", 110, 80, 50, 25, 18),
                new DoughInfo("Сырники запечённые", 30, 40, 40, 30, 8)
            };
            foreach (var d in doughTypes)
                foreach (var f in fillings)
                {
                    var ings = new List<Ingredient>();
                    ings.Add(I("мука", d.Flour));
                    ings.Add(I("молоко", d.Milk));
                    ings.Add(I("яйца", d.Egg));
                    ings.Add(I("сахар", 20));
                    ings.Add(I("масло подсолнечное", d.Oil));
                    if (!string.IsNullOrEmpty(f.Ing)) ings.Add(I(f.Ing, f.G));
                    L.Add(Make(d.Name + " " + f.Name,
                        CookingInstructions.Bakery(d.Name, f.Ing), d.Minutes, Veg, ings.ToArray()));
                }
        }

        // ========== НАПИТКИ: 70 ==========
        private static void BuildDrinks(List<Recipe> L)
        {
            var drinks = new List<string>
            {
                "Компот из сухофруктов", "Компот из яблок", "Компот из ягод",
                "Компот из вишни", "Компот из абрикосов", "Компот из груш",
                "Компот из слив", "Компот из айвы", "Компот смешанный",
                "Кисель ягодный", "Кисель молочный", "Кисель овсяный",
                "Кисель клюквенный", "Кисель шоколадный",
                "Морс клюквенный", "Морс брусничный", "Морс смородиновый",
                "Морс малиновый", "Морс облепиховый",
                "Смузи банановый", "Смузи ягодный", "Смузи творожный",
                "Смузи овсяный", "Смузи зелёный", "Смузи тыквенный",
                "Смузи манговый", "Смузи клубничный",
                "Молочный коктейль", "Коктейль банановый", "Коктейль шоколадный",
                "Какао на молоке", "Какао с корицей", "Горячий шоколад",
                "Кофе с молоком", "Кофе латте", "Кофе капучино", "Кофе по-венски",
                "Чай с лимоном", "Чай с молоком", "Чай с мятой", "Чай с имбирём",
                "Чай зелёный", "Чай облепиховый", "Чай фруктовый",
                "Отвар шиповника", "Отвар ромашки", "Отвар мяты",
                "Квас хлебный", "Квас свекольный", "Квас окрошечный",
                "Лимонад домашний", "Лимонад мятный", "Лимонад ягодный",
                "Вода с лимоном и мятой", "Вода с огурцом",
                "Молоко с мёдом", "Молоко с корицей", "Золотое молоко",
                "Кефир с ягодами", "Кефир с зеленью", "Айран домашний",
                "Йогурт питьевой домашний", "Ряженка домашняя", "Простокваша",
                "Сбитень", "Узвар", "Взвар", "Глинтвейн безалкогольный",
                "Пунш фруктовый", "Мохито безалкогольный"
            };
            foreach (var d in drinks)
            {
                var ings = new List<Ingredient>();
                if (d.Contains("Компот") || d.Contains("Узвар") || d.Contains("Взвар") || d.Contains("Пунш"))
                {
                    ings.Add(I("яблоко", 100));
                    ings.Add(I("сахар", 25));
                }
                else if (d.Contains("Кисель"))
                {
                    ings.Add(I("ягоды", 60));
                    ings.Add(I("сахар", 25));
                    ings.Add(I("мука", 12));
                }
                else if (d.Contains("Морс"))
                {
                    ings.Add(I("ягоды", 100));
                    ings.Add(I("сахар", 20));
                }
                else if (d.Contains("Смузи"))
                {
                    ings.Add(I(d.Contains("банан") ? "банан" : "ягоды", 120));
                    ings.Add(I(d.Contains("творож") ? "творог" : "молоко", 150));
                }
                else if (d.Contains("Какао") || d.Contains("шоколад"))
                {
                    ings.Add(I("какао", 10));
                    ings.Add(I("молоко", 250));
                    ings.Add(I("сахар", 15));
                }
                else if (d.Contains("Коктейль") || d.Contains("коктейль"))
                {
                    ings.Add(I("молоко", 200));
                    ings.Add(I("банан", 100));
                    ings.Add(I("сахар", 10));
                }
                else if (d.Contains("Кефир") || d.Contains("Айран") || d.Contains("Простокваш"))
                {
                    ings.Add(I("кефир", 250));
                    ings.Add(I("ягоды", 60));
                }
                else if (d.Contains("мёдом") || d.Contains("Молоко") || d.Contains("Золотое"))
                {
                    ings.Add(I("молоко", 250));
                    ings.Add(I("мёд", 20));
                }
                else if (d.Contains("Лимонад") || d.Contains("лимона") || d.Contains("Мохито"))
                {
                    ings.Add(I("лимон", 60));
                    ings.Add(I("сахар", 30));
                }
                else if (d.Contains("Кофе"))
                {
                    ings.Add(I("молоко", 150));
                    ings.Add(I("сахар", 10));
                }
                else if (d.Contains("Чай") || d.Contains("Отвар") || d.Contains("Глинтвейн"))
                {
                    ings.Add(I("лимон", 30));
                    ings.Add(I("сахар", 15));
                }
                else if (d.Contains("Квас"))
                {
                    ings.Add(I("хлеб", 100));
                    ings.Add(I("сахар", 40));
                }
                else if (d.Contains("шиповник"))
                {
                    ings.Add(I("ягоды", 50));
                    ings.Add(I("сахар", 20));
                }
                else
                {
                    ings.Add(I("молоко", 250));
                    ings.Add(I("сахар", 15));
                }
                L.Add(Make(d, CookingInstructions.Drink(d), 25, Vegan, ings.ToArray()));
            }
        }

        // ========== БУТЕРБРОДЫ: 20×4 = 80 ==========
        private static void BuildSandwiches(List<Recipe> L)
        {
            var toppings = new List<FillingInfo>
            {
                new FillingInfo("с сыром", "сыр", 40),
                new FillingInfo("с творожным сыром", "творог", 60),
                new FillingInfo("с яйцом", "яйца", 50),
                new FillingInfo("с помидором", "помидор", 80),
                new FillingInfo("с огурцом", "огурец", 80),
                new FillingInfo("с авокадо", "овощная смесь", 80),
                new FillingInfo("с курицей", "куриное филе", 80),
                new FillingInfo("с рыбой", "рыба", 70),
                new FillingInfo("с креветками", "креветки", 70),
                new FillingInfo("с грибами", "грибы", 80),
                new FillingInfo("с зеленью", "зелень", 20),
                new FillingInfo("с хумусом", "нут", 70),
                new FillingInfo("с фасолью", "фасоль консервированная", 70),
                new FillingInfo("с печёным перцем", "перец", 80),
                new FillingInfo("с кабачком", "овощная смесь", 80),
                new FillingInfo("с морковью", "морковь", 60),
                new FillingInfo("с яблоком и сыром", "яблоко", 60),
                new FillingInfo("с бананом и мёдом", "банан", 80),
                new FillingInfo("с творогом и ягодами", "творог", 70),
                new FillingInfo("с ореховой пастой", "арахис", 30)
            };
            var styles = new[]
            {
                new { Name = "Бутерброд", Hot = false, Bread = 40 },
                new { Name = "Тост", Hot = true, Bread = 40 },
                new { Name = "Гренка", Hot = true, Bread = 50 },
                new { Name = "Открытый сэндвич", Hot = false, Bread = 60 }
            };
            foreach (var t in toppings)
                foreach (var st in styles)
                {
                    var ings = new List<Ingredient>();
                    ings.Add(I("хлеб", st.Bread));
                    ings.Add(I(t.Ing, t.G));
                    ings.Add(I("масло сливочное", 8));
                    if (st.Hot) ings.Add(I("сыр", 20));
                    ings.Add(I("зелень", 5));
                    L.Add(Make(st.Name + " " + t.Name,
                        CookingInstructions.Sandwich(t.Ing, st.Hot),
                        st.Hot ? 15 : 8, Veg, ings.ToArray()));
                }
        }

        // ========== СОУСЫ: 70 ==========
        private static void BuildSauces(List<Recipe> L)
        {
            var sauces = new List<string>
            {
                "Соус сметанный классический", "Соус сметанный с чесноком",
                "Соус сметанный с зеленью", "Соус сметанный с грибами",
                "Соус бешамель", "Соус бешамель с сыром", "Соус сырный",
                "Соус томатный базовый", "Соус томатный с базиликом",
                "Соус томатный острый", "Соус болоньезе", "Соус маринара",
                "Соус сливочный", "Соус сливочно-чесночный", "Соус альфредо",
                "Соус грибной", "Соус грибной сливочный",
                "Соус горчичный", "Соус медово-горчичный",
                "Соус терияки", "Соус соевый с чесноком", "Соус кисло-сладкий",
                "Соус карри", "Соус кокосовый карри",
                "Соус песто", "Соус песто из зелени", "Соус чимичурри",
                "Соус аджика", "Соус сацебели", "Соус ткемали",
                "Соус наршараб", "Соус гранатовый",
                "Соус хрен со сметаной", "Соус хреновый",
                "Соус тартар", "Соус айоли", "Соус голландский",
                "Соус винегрет", "Соус цезарь", "Соус тысяча островов",
                "Соус йогуртовый", "Соус йогуртовый с огурцом", "Соус дзадзики",
                "Соус тахини", "Соус кунжутный", "Соус ореховый",
                "Соус сациви", "Соус баже",
                "Соус луковый", "Соус луковый карамелизованный",
                "Соус яблочный", "Соус клюквенный", "Соус брусничный",
                "Соус апельсиновый", "Соус лимонный",
                "Соус укропный", "Соус петрушковый", "Соус базиликовый",
                "Соус перечный", "Соус паприковый", "Соус чили",
                "Соус барбекю", "Соус чили-лайм", "Соус имбирный",
                "Соус кунжутно-имбирный", "Соус мисо",
                "Соус для рыбы", "Соус для мяса", "Соус для овощей",
                "Соус для пасты", "Соус для салата универсальный"
            };
            foreach (var s in sauces)
            {
                var ings = new List<Ingredient>();
                if (s.Contains("сметан")) ings.Add(I("сметана", 100));
                else if (s.Contains("бешамель") || s.Contains("сырн") || s.Contains("сливочн") ||
                         s.Contains("альфредо") || s.Contains("голландский"))
                {
                    ings.Add(I("молоко", 150));
                    ings.Add(I("масло сливочное", 20));
                    ings.Add(I("мука", 15));
                }
                else if (s.Contains("томатн") || s.Contains("болоньезе") || s.Contains("маринара") ||
                         s.Contains("аджика") || s.Contains("сацебели") || s.Contains("барбекю"))
                {
                    ings.Add(I("томатная паста", 60));
                    ings.Add(I("помидор", 100));
                }
                else if (s.Contains("йогурт") || s.Contains("дзадзики"))
                {
                    ings.Add(I("йогурт", 120));
                    ings.Add(I("огурец", 60));
                }
                else if (s.Contains("песто") || s.Contains("чимичурри") || s.Contains("укропн") ||
                         s.Contains("петрушк") || s.Contains("базилик"))
                {
                    ings.Add(I("зелень", 50));
                    ings.Add(I("масло оливковое", 40));
                }
                else if (s.Contains("орех") || s.Contains("тахини") || s.Contains("кунжут") ||
                         s.Contains("сациви") || s.Contains("баже"))
                {
                    ings.Add(I("орехи", 50));
                    ings.Add(I("масло подсолнечное", 20));
                }
                else if (s.Contains("яблочн")) ings.Add(I("яблоко", 100));
                else if (s.Contains("клюкв") || s.Contains("бруснич")) ings.Add(I("ягоды", 100));
                else if (s.Contains("апельсин")) ings.Add(I("апельсин", 100));
                else if (s.Contains("лимон")) ings.Add(I("лимон", 50));
                else if (s.Contains("гранат") || s.Contains("наршараб") || s.Contains("ткемали"))
                    ings.Add(I("ягоды", 80));
                else if (s.Contains("гриб")) ings.Add(I("грибы", 100));
                else if (s.Contains("луков")) ings.Add(I("лук", 120));
                else
                {
                    ings.Add(I("масло подсолнечное", 30));
                    ings.Add(I("мука", 10));
                }
                if (s.Contains("чеснок") || s.Contains("айоли")) ings.Add(I("чеснок", 8));
                if (s.Contains("сыр")) ings.Add(I("сыр", 40));
                if (s.Contains("горчиц") || s.Contains("тартар") || s.Contains("цезарь"))
                    ings.Add(I("сахар", 5));
                if (s.Contains("мёд") || s.Contains("медов")) ings.Add(I("мёд", 20));
                if (s.Contains("яйц") || s.Contains("голландский") || s.Contains("тартар"))
                    ings.Add(I("яйца", 40));
                ings.Add(I("соль", 3));
                L.Add(Make(s, CookingInstructions.Sauce(s), 15, Vegan, ings.ToArray()));
            }
        }

        // ========== ЗАГОТОВКИ: 66 ==========
        private static void BuildPreserves(List<Recipe> L)
        {
            var preserves = new List<string>
            {
                "Огурцы солёные в банке", "Огурцы маринованные", "Огурцы малосольные",
                "Помидоры маринованные", "Помидоры в собственном соку", "Помидоры вяленые",
                "Капуста квашеная классическая", "Капуста квашеная с клюквой",
                "Капуста маринованная быстрая", "Капуста по-корейски",
                "Морковь по-корейски", "Свекла маринованная",
                "Кабачки маринованные", "Кабачки в томате", "Икра кабачковая на зиму",
                "Баклажаны в томате", "Баклажаны по-грузински", "Аджапсандал на зиму",
                "Перец маринованный", "Перец фаршированный на зиму", "Лечо домашнее",
                "Салат из огурцов на зиму", "Салат из помидоров на зиму",
                "Салат ассорти овощной", "Салат из капусты на зиму",
                "Грибы маринованные", "Грибы солёные", "Грибы в масле",
                "Чеснок маринованный", "Черемша маринованная",
                "Варенье из яблок", "Варенье из груш", "Варенье из слив",
                "Варенье из клубники", "Варенье из малины", "Варенье из смородины",
                "Варенье из вишни", "Варенье из абрикосов", "Варенье из тыквы",
                "Джем яблочный", "Джем ягодный", "Конфитюр из слив",
                "Повидло яблочное", "Повидло сливовое",
                "Компот из яблок на зиму", "Компот из вишни на зиму",
                "Компот из ягод на зиму", "Компот ассорти",
                "Сок яблочный домашний", "Сок томатный домашний",
                "Аджика домашняя", "Хрен столовый", "Горчица домашняя",
                "Ткемали домашний", "Сацебели на зиму",
                "Зелень сушёная", "Овощи сушёные", "Яблоки сушёные",
                "Груши сушёные", "Ягоды сушёные", "Грибы сушёные",
                "Заморозка ягод", "Заморозка овощей", "Заморозка зелени",
                "Бульон концентрированный", "Паста томатная домашняя"
            };
            foreach (var p in preserves)
            {
                var ings = new List<Ingredient>();
                if (p.Contains("Огурц") || p.Contains("огурц")) ings.Add(I("огурец", 500));
                else if (p.Contains("Помидор") || p.Contains("помидор") || p.Contains("томатн"))
                    ings.Add(I("помидор", 500));
                else if (p.Contains("Капуст") || p.Contains("капуст")) ings.Add(I("капуста", 500));
                else if (p.Contains("Морков")) ings.Add(I("морковь", 500));
                else if (p.Contains("Свекл")) ings.Add(I("свекла", 500));
                else if (p.Contains("Кабачк") || p.Contains("кабачк")) ings.Add(I("овощная смесь", 500));
                else if (p.Contains("Баклажан") || p.Contains("Аджапсандал") || p.Contains("Лечо"))
                    ings.Add(I("овощная смесь", 500));
                else if (p.Contains("Перец")) ings.Add(I("перец", 500));
                else if (p.Contains("Гриб") || p.Contains("гриб")) ings.Add(I("грибы", 500));
                else if (p.Contains("Чеснок") || p.Contains("Черемш")) ings.Add(I("чеснок", 200));
                else if (p.Contains("яблок") || p.Contains("Яблок")) ings.Add(I("яблоко", 500));
                else if (p.Contains("груш") || p.Contains("Груш")) ings.Add(I("груша", 500));
                else if (p.Contains("слив") || p.Contains("Слив")) ings.Add(I("ягоды", 500));
                else if (p.Contains("клубник") || p.Contains("малин") || p.Contains("смородин") ||
                         p.Contains("вишн") || p.Contains("абрикос") || p.Contains("ягод") || p.Contains("Ягод"))
                    ings.Add(I("ягоды", 500));
                else if (p.Contains("тыкв")) ings.Add(I("тыква", 500));
                else if (p.Contains("Зелень") || p.Contains("зелени")) ings.Add(I("зелень", 200));
                else if (p.Contains("Хрен") || p.Contains("Горчиц") || p.Contains("Аджика"))
                    ings.Add(I("чеснок", 150));
                else if (p.Contains("Ткемали") || p.Contains("Сацебели")) ings.Add(I("ягоды", 400));
                else ings.Add(I("овощная смесь", 500));
                if (p.Contains("Варенье") || p.Contains("Джем") || p.Contains("Конфитюр") ||
                    p.Contains("Повидло") || p.Contains("Компот"))
                    ings.Add(I("сахар", 300));
                else
                    ings.Add(I("сахар", 30));
                ings.Add(I("соль", 20));
                if (p.Contains("маринад") || p.Contains("маринован")) ings.Add(I("лимон", 20));
                if (p.Contains("томате") || p.Contains("Лечо") || p.Contains("Аджика"))
                    ings.Add(I("томатная паста", 50));
                L.Add(Make(p, CookingInstructions.Preserve(p), 60, Vegan, ings.ToArray()));
            }
        }
    }
}