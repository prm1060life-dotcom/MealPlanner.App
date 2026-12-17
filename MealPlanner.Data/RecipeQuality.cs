using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    public static class RecipeQuality
    {
        public static int TitlesFixed;
        public static int InstructionsRebuilt;

        // === БЕЛКИ: канон ингредиента -> ключ ===
        private static readonly Dictionary<string, string> CanonToProtein =
            new Dictionary<string, string>
        {
            { "куриное филе", "курица" }, { "индейка", "индейка" },
            { "говядина", "говядина" }, { "свинина", "свинина" },
            { "баранина", "баранина" }, { "фарш", "фарш" }, { "печень", "печень" },
            { "рыба", "рыба" }, { "рыба копченая", "рыба" }, { "сельдь", "рыба" },
            { "креветки", "рыба" }, { "кальмар", "рыба" }
        };

        private static readonly HashSet<string> MeatProteins =
            new HashSet<string> { "курица", "индейка", "говядина", "свинина", "баранина", "фарш", "печень" };

        // Формы слов: nom, gen, dat, acc, ins, adjF, adjN, adjM, adjPl
        private static readonly Dictionary<string, string[]> Forms =
            new Dictionary<string, string[]>
        {
            { "курица",   new[] { "курица","курицы","курице","курицу","курицей","куриная","куриное","куриный","куриные" } },
            { "индейка",  new[] { "индейка","индейки","индейке","индейку","индейкой","индеечья","индеечье","индеечий","индеечьи" } },
            { "говядина", new[] { "говядина","говядины","говядине","говядину","говядиной","говяжья","говяжье","говяжий","говяжьи" } },
            { "свинина",  new[] { "свинина","свинины","свинине","свинину","свининой","свиная","свиное","свиной","свиные" } },
            { "баранина", new[] { "баранина","баранины","баранине","баранину","бараниной","баранья","баранье","бараний","бараньи" } },
            { "рыба",     new[] { "рыба","рыбы","рыбе","рыбу","рыбой","рыбная","рыбное","рыбный","рыбные" } },
            { "фарш",     new[] { "фарш","фарша","фаршу","фарш","фаршем","фарш","фарш","фарш","фарш" } },
            { "печень",   new[] { "печень","печени","печени","печень","печенью","печеночная","печеночное","печеночный","печеночные" } }
        };

        // слово -> (белок, индекс формы)
        private static readonly Dictionary<string, KeyValuePair<string, int>> WordIndex =
            new Dictionary<string, KeyValuePair<string, int>>();

        static RecipeQuality()
        {
            foreach (var kv in Forms)
                for (int i = 0; i < kv.Value.Length; i++)
                {
                    string w = Norm(kv.Value[i]);
                    if (!WordIndex.ContainsKey(w))
                        WordIndex[w] = new KeyValuePair<string, int>(kv.Key, i);
                }
            // частые别名
            AddAlias("цыпленок", "курица", 0); AddAlias("цыпленка", "курица", 1);
            AddAlias("цыпленку", "курица", 2); AddAlias("цыпленком", "курица", 4);
            AddAlias("куриного", "курица", 1); AddAlias("куриным", "курица", 4);
            AddAlias("говяжьего", "говядина", 1); AddAlias("телятина", "говядина", 0);
            AddAlias("телятины", "говядина", 1);
        }

        private static void AddAlias(string word, string protein, int slot)
        {
            string w = Norm(word);
            if (!WordIndex.ContainsKey(w))
                WordIndex[w] = new KeyValuePair<string, int>(protein, slot);
        }

        private static string Norm(string s)
        {
            return (s ?? "").ToLower().Replace('ё', 'е').Trim();
        }

        // === ГЛАВНЫЙ ВХОД: чинит список рецептов (идемпотентно) ===
        public static List<Recipe> FixAll(List<Recipe> recipes)
        {
            TitlesFixed = 0;
            InstructionsRebuilt = 0;
            if (recipes == null) return recipes;
            foreach (var r in recipes) Fix(r);
            return recipes;
        }

        public static void Fix(Recipe r)
        {
            if (r == null) return;
            string protein = MainProtein(r);
            FixTitle(r, protein);
            if (!InstructionsValid(r, protein))
            {
                r.Instructions = BuildInstructions(r, protein);
                InstructionsRebuilt++;
            }
        }

        private static string MainProtein(Recipe r)
        {
            if (r.Ingredients == null) return null;
            foreach (var ing in r.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                string canon = IngredientNormalizer.Normalize(ing.ProductName);
                string p;
                if (CanonToProtein.TryGetValue(canon, out p)) return p;
            }
            return null;
        }

        // === НАЗВАНИЕ: белок в названии = белок в ингредиентах ===
        private static void FixTitle(Recipe r, string protein)
        {
            if (string.IsNullOrWhiteSpace(r.Title)) return;
            string title = r.Title;
            bool changed = false;

            foreach (var kv in WordIndex)
            {
                string pattern = @"\b" + Regex.Escape(kv.Key) + @"\b";
                title = Regex.Replace(title, pattern, m =>
                {
                    string target;
                    if (protein != null)
                    {
                        if (kv.Value.Key == protein) return m.Value;
                        target = Forms[protein][kv.Value.Value];
                    }
                    else
                    {
                        target = MainIngredientName(r);
                        if (target.Length == 0) return m.Value;
                    }
                    changed = true;
                    if (char.IsUpper(m.Value[0]))
                        target = char.ToUpper(target[0]) + target.Substring(1);
                    return target;
                }, RegexOptions.IgnoreCase);
            }

            if (changed)
            {
                r.Title = Regex.Replace(title, @"\s{2,}", " ").Trim();
                TitlesFixed++;
            }
        }

        private static string MainIngredientName(Recipe r)
        {
            if (r.Ingredients == null) return "";
            foreach (var ing in r.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                string canon = IngredientNormalizer.Normalize(ing.ProductName);
                if (canon == "соль" || canon == "сахар" || canon == "вода") continue;
                return IngredientNormalizer.DisplayName(ing.ProductName).ToLower();
            }
            return "";
        }

        // === ПРОВЕРКА СУЩЕСТВУЮЩИХ ШАГОВ ===
        private static bool InstructionsValid(Recipe r, string protein)
        {
            string ins = Norm(r.Instructions);
            if (ins.Length < 10) return false;

            bool hasMeat = protein != null && MeatProteins.Contains(protein);
            if (Regex.IsMatch(ins, @"\bмяс\w*") && !hasMeat) return false;

            foreach (var kv in WordIndex)
            {
                if (!Regex.IsMatch(ins, @"\b" + Regex.Escape(kv.Key) + @"\b")) continue;
                if (protein == null || kv.Value.Key != protein) return false;
            }

            if (Category(r, protein) == "каша" &&
                !Regex.IsMatch(ins, "вар|томл|запар|кипят")) return false;

            return true;
        }

        // === ТИП БЛЮДА ===
        private static readonly HashSet<string> Grains =
            new HashSet<string> { "гречка", "рис", "овсяные хлопья", "кукурузная крупа" };
        private static readonly HashSet<string> Liquids =
            new HashSet<string> { "молоко", "вода", "сливки", "кефир" };
        private static readonly HashSet<string> Veg =
            new HashSet<string> { "картофель","морковь","лук","чеснок","капуста","свекла","огурец",
                                  "помидор","перец","тыква","грибы","овощная смесь","зелень",
                                  "кабачок","цукини","баклажан","брокколи","цветная капуста" };

        private static string Category(Recipe r, string protein)
        {
            string t = Norm(r.Title);
            bool hasGrain = false, hasLiquid = false, hasTvorog = false, hasEggs = false, hasFlour = false;
            if (r.Ingredients != null)
                foreach (var ing in r.Ingredients)
                {
                    if (ing == null) continue;
                    string c = IngredientNormalizer.Normalize(ing.ProductName);
                    if (Grains.Contains(c)) hasGrain = true;
                    if (Liquids.Contains(c)) hasLiquid = true;
                    if (c == "творог") hasTvorog = true;
                    if (c == "яйца") hasEggs = true;
                    if (c == "мука") hasFlour = true;
                }

            if (t.Contains("компот") || t.Contains("морс") || t.Contains("кисель") || t.Contains("какао")) return "напиток";
            if (t.Contains("салат") || t.Contains("винегрет")) return "салат";
            if (t.Contains("каша") || (hasGrain && hasLiquid && !t.Contains("суп"))) return "каша";
            if (t.Contains("суп") || t.Contains("борщ") || t.Contains("щи ") || t.Contains("уха") ||
                t.Contains("рассольник") || t.Contains("солянка")) return "суп";
            if (t.Contains("сырник") || (hasTvorog && t.Contains("запеканк"))) return "творог";
            if (t.Contains("оладьи") || t.Contains("блин") || t.Contains("панкейк") || (hasFlour && hasEggs && hasLiquid && protein == null && !hasGrain)) return "оладьи";
            if (hasEggs && (t.Contains("омлет") || t.Contains("яичниц") || t.Contains("фриттат"))) return "яйца";
            if (protein == "рыба") return "рыба";
            if (protein != null && MeatProteins.Contains(protein)) return "мясо";
            if (hasGrain && !hasLiquid) return "гарнир";
            if (t.Contains("запеканк")) return "творог";
            return "овощи";
        }

        // === ПОСТРОЕНИЕ ШАГОВ ПО ТИПУ БЛЮДА ===
        private static bool TryGet(Recipe r, string canon, out string name, out double grams)
        {
            name = ""; grams = 0;
            if (r.Ingredients == null) return false;
            foreach (var ing in r.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                if (IngredientNormalizer.Normalize(ing.ProductName) != canon) continue;
                name = IngredientNormalizer.DisplayName(ing.ProductName).ToLower();
                grams = ing.AmountGrams;
                return true;
            }
            return false;
        }

        private static string Amt(string canon, double g)
        {
            if (g <= 0) return "";
            if (Liquids.Contains(canon))
                return g >= 1000 ? (g / 1000.0).ToString("0.##") + " л" : g.ToString("F0") + " мл";
            return g >= 1000 ? (g / 1000.0).ToString("0.##") + " кг" : g.ToString("F0") + " г";
        }

        private static string IngList(Recipe r)
        {
            var sb = new StringBuilder();
            if (r.Ingredients != null)
                foreach (var ing in r.Ingredients)
                {
                    if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                    if (sb.Length > 0) sb.Append(", ");
                    string canon = IngredientNormalizer.Normalize(ing.ProductName);
                    sb.Append(IngredientNormalizer.DisplayName(ing.ProductName).ToLower());
                    string a = Amt(canon, ing.AmountGrams);
                    if (a.Length > 0) sb.Append(" — ").Append(a);
                }
            return sb.ToString();
        }

        private static string BuildInstructions(Recipe r, string protein)
        {
            string cat = Category(r, protein);
            int time = r.CookTimeMinutes > 0 ? r.CookTimeMinutes : 25;
            var s = new List<string>();
            string n; double g;

            s.Add("Подготовьте продукты: " + IngList(r) + ".");

            if (cat == "каша")
            {
                string grain = null, grainName = ""; double grainG = 0;
                foreach (var gr in Grains)
                    if (TryGet(r, gr, out n, out g)) { grain = gr; grainName = n; grainG = g; break; }
                if (grain != null && grain != "овсяные хлопья")
                    s.Add("Промойте " + grainName + " (" + Amt(grain, grainG) + ") холодной водой.");
                string liquidCanon = TryGet(r, "молоко", out n, out g) ? "молоко" : (TryGet(r, "вода", out n, out g) ? "вода" : null);
                if (liquidCanon != null)
                    s.Add("Влейте в кастрюлю " + n + " (" + Amt(liquidCanon, g) + "), доведите до кипения на среднем огне.");
                if (grain != null)
                    s.Add("Всыпьте " + grainName + ", убавьте огонь до минимума и варите " + time + " мин, периодически помешивая.");
                if (TryGet(r, "сахар", out n, out g))
                    s.Add("Добавьте сахар (" + Amt("сахар", g) + ") и щепотку соли, перемешайте.");
                if (TryGet(r, "масло сливочное", out n, out g))
                    s.Add("Снимите с огня, добавьте сливочное масло (" + Amt("масло сливочное", g) + "), накройте крышкой и дайте настояться 5 мин.");
                s.Add("Подавайте тёплой. Фрукты, ягоды или мёд добавляйте прямо в тарелку.");
            }
            else if (cat == "суп")
            {
                if (protein != null && MeatProteins.Contains(protein))
                    s.Add("Мясо залейте водой, доведите до кипения, снимите пену и варите 30–40 мин на слабом огне.");
                s.Add("Овощи очистите и нарежьте кубиками или соломкой.");
                if (TryGet(r, "картофель", out n, out g))
                    s.Add("В кипящую воду или бульон добавьте картофель (" + Amt("картофель", g) + "), варите 10 мин.");
                s.Add("Добавьте остальные овощи, посолите и варите ещё 10–15 мин до мягкости.");
                if (TryGet(r, "зелень", out n, out g))
                    s.Add("В конце добавьте зелень, накройте крышкой и дайте настояться 5–10 мин.");
            }
            else if (cat == "мясо")
            {
                string pname = Forms[protein][0];
                if (protein == "фарш")
                    s.Add("Фарш перемешайте с мелко нарезанным луком, солью и специями.");
                else
                    s.Add("Мясо (" + pname + ") промойте, обсушите и нарежьте порционными кусками.");
                if (TryGet(r, "лук", out n, out g) || TryGet(r, "морковь", out n, out g))
                    s.Add("Лук и морковь очистите и мелко нарежьте.");
                if (TryGet(r, "масло подсолнечное", out n, out g) || TryGet(r, "масло оливковое", out n, out g))
                    s.Add("Разогрейте масло в сковороде и обжарьте " + pname + " 5–7 мин до лёгкой корочки.");
                s.Add("Добавьте овощи, влейте 50–100 мл воды, накройте крышкой и тушите " + Math.Max(10, time - 10) + " мин на слабом огне.");
                if (TryGet(r, "гречка", out n, out g) || TryGet(r, "рис", out n, out g) || TryGet(r, "макароны", out n, out g))
                    s.Add("Отдельно отварите гарнир (" + n + ", " + Amt(IngredientNormalizer.Normalize(n), g) + ") в подсоленной воде до готовности.");
                s.Add("Посолите, добавьте зелень и подавайте горячим.");
            }
            else if (cat == "рыба")
            {
                s.Add("Рыбу промойте, обсушите бумажным полотенцем и посолите.");
                if (TryGet(r, "лимон", out n, out g))
                    s.Add("Лимон нарежьте кружочками, овощи — соломкой.");
                s.Add("Обжарьте рыбу на масле по 3–4 мин с каждой стороны или запекайте 20 мин при 180°C.");
                s.Add("Добавьте овощи и лимон, накройте крышкой и доведите до готовности 5–7 мин.");
                s.Add("Подавайте с зеленью.");
            }
            else if (cat == "творог")
            {
                if (TryGet(r, "творог", out n, out g))
                    s.Add("Творог (" + Amt("творог", g) + ") разомните вилкой.");
                if (TryGet(r, "яйца", out n, out g))
                    s.Add("Добавьте яйца, сахар и щепотку соли, перемешайте до однородности.");
                if (TryGet(r, "мука", out n, out g))
                    s.Add("Всыпьте муку (" + Amt("мука", g) + ") и замесите мягкую массу.");
                if (Norm(r.Title).Contains("сырник"))
                    s.Add("Сформируйте сырники и обжарьте на масле по 2–3 мин с каждой стороны на среднем огне.");
                else
                    s.Add("Выложите массу в форму и запекайте " + time + " мин при 180°C до румяной корочки.");
                if (TryGet(r, "сметана", out n, out g))
                    s.Add("Подавайте со сметаной.");
            }
            else if (cat == "яйца")
            {
                if (Norm(r.Title).Contains("омлет"))
                    s.Add("Яйца взбейте с молоком и щепоткой соли до однородности.");
                else
                    s.Add("Разогрейте сковороду с маслом.");
                s.Add("Добавьте нарезанные овощи или тёртый сыр, если они есть в составе.");
                s.Add("Вылейте яйца на сковороду и готовьте под крышкой 5–7 мин на слабом огне.");
                s.Add("Посыпьте зеленью и подавайте.");
            }
            else if (cat == "гарнир")
            {
                string grain = null, grainName = ""; double grainG = 0;
                foreach (var gr in Grains)
                    if (TryGet(r, gr, out n, out g)) { grain = gr; grainName = n; grainG = g; break; }
                if (TryGet(r, "макароны", out n, out g)) { grain = "макароны"; grainName = n; grainG = g; }
                if (grain != null)
                {
                    if (grain == "макароны")
                        s.Add("Отварите макароны (" + Amt(grain, grainG) + ") в подсоленной воде до готовности, откиньте на дуршлаг.");
                    else
                    {
                        s.Add("Промойте " + grainName + " (" + Amt(grain, grainG) + "), залейте водой 1:2, посолите.");
                        s.Add("Доведите до кипения и варите под крышкой на слабом огне " + time + " мин до впитывания воды.");
                    }
                }
                if (TryGet(r, "масло сливочное", out n, out g) || TryGet(r, "масло подсолнечное", out n, out g))
                    s.Add("Добавьте масло, перемешайте и дайте постоять 5 мин под крышкой.");
            }
            else if (cat == "салат")
            {
                s.Add("Продукты, требующие варки (овощи, яйца), отварите и остудите.");
                s.Add("Нарежьте всё кубиками или соломкой.");
                if (TryGet(r, "масло подсолнечное", out n, out g) || TryGet(r, "масло оливковое", out n, out g) || TryGet(r, "сметана", out n, out g))
                    s.Add("Заправьте (" + n + "), посолите и аккуратно перемешайте.");
                s.Add("Дайте салату постоять 5 мин перед подачей.");
            }
            else if (cat == "оладьи")
            {
                s.Add("Смешайте яйца, молоко или кефир, сахар и щепотку соли.");
                s.Add("Всыпьте муку и замесите тесто без комков, консистенции густой сметаны.");
                s.Add("Жарьте на разогретой сковороде с маслом по 1–2 мин с каждой стороны на среднем огне.");
                s.Add("Подавайте тёплыми.");
            }
            else if (cat == "напиток")
            {
                if (TryGet(r, "вода", out n, out g))
                    s.Add("Воду (" + Amt("вода", g) + ") доведите до кипения.");
                s.Add("Добавьте фрукты, ягоды или какао и сахар по составу.");
                s.Add("Варите 5–10 мин на слабом огне, затем дайте настояться под крышкой 10 мин.");
            }
            else
            {
                s.Add("Овощи и зелень очистите и нарежьте.");
                if (TryGet(r, "масло подсолнечное", out n, out g) || TryGet(r, "масло оливковое", out n, out g))
                    s.Add("Обжарьте лук и морковь на масле 3–4 мин.");
                s.Add("Добавьте остальные ингредиенты, влейте 50–100 мл воды и тушите под крышкой " + time + " мин.");
                s.Add("Посолите, добавьте зелень и подавайте.");
            }

            var sb = new StringBuilder();
            for (int i = 0; i < s.Count; i++)
                sb.AppendLine((i + 1) + ". " + s[i]);
            return sb.ToString().Trim();
        }
    }
}