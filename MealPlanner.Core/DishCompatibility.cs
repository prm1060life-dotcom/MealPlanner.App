using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public enum DishRole
    {
        Soup, Garnish, Protein, Main, Salad, Porridge, Curd, Bakery, Drink, Other
    }

    public static class DishCompatibility
    {
        private static readonly string[] HeavyWords =
        {
            "жарен", "свинин", "баранин", "шпик", "сало", "фритюр", "копчен",
            "майонез", "отбивн", "шницель", "бифштекс", "бефстроганов",
            "гуляш", "жаркое", "поджарк", "азу", "солянк", "шашлык",
            "котлеты по-киевски", "эскалоп", "ромштекс", "антрекот", "люля"
        };

        private static readonly string[] LightWords =
        {
            "рыб", "творог", "овощ", "салат", "суп", "каша", "омлет",
            "запечен", "отварн", "паров", "тушен", "припущен", "суфле", "пудинг"
        };

        public static DishRole DetectRole(string title)
        {
            if (string.IsNullOrEmpty(title)) return DishRole.Other;
            string t = title.ToLower();

            // НАПИТКИ — отдельная роль
            if (IsDrink(title)) return DishRole.Drink;

            if (Contains(t, "суп", "борщ", "рассольник", "солянк", "харчо", "уха",
                          "бульон", "щи ", "свекольник", "окрошка", "ботвинья"))
                return DishRole.Soup;
            if (Contains(t, "салат", "винегрет", "хумус", "чука"))
                return DishRole.Salad;
            if (Contains(t, "каша", "овсян", "геркулес", "манн", "пшен", "перлов", "овсяноблин", "гранола"))
                return DishRole.Porridge;
            if (Contains(t, "сырник", "творог", "запеканк", "вареник"))
                return DishRole.Curd;
            if (Contains(t, "блин", "оладь", "пирог", "булоч", "шарлотк", "кекс", "торт", "компот", "кисель"))
                return DishRole.Bakery;
            if (Contains(t, "омлет", "яичниц", "яичная кашка", "драчена", "скрэмбл", "яйца варёные"))
                return DishRole.Protein;

            bool garnish = Contains(t, "гречк", "рис", "паста", "макарон", "картоф", "пюре",
                                     "спагетти", "лазань", "булгур", "кускус", "полента");
            bool protein = Contains(t, "кури", "говядин", "свинин", "рыб", "котлет", "тефтел",
                                     "индейк", "фарш", "мясо", "форель", "семг", "треск",
                                     "скумбр", "минтай", "креветк", "кальмар", "баранин",
                                     "телятин", "биточк", "гуляш", "бефстроганов", "жаркое",
                                     "плов", "голубц", "азу", "поджарк", "зразы", "рулет", "печень");

            bool selfContained = Contains(t, "плов", "голубц", "запеканка картофельн",
                                          "макаронник", "лазань", "жаркое по-домашнему",
                                          "азу", "по-русски", "с картофелем", "с пюре",
                                          "с гречкой", "с рисом", "с макаронами", "солянка на сковороде",
                                          "драники", "паста с", "макароны по-флотски", "рис с");

            if (selfContained) return DishRole.Main;
            if (garnish && protein) return DishRole.Main;
            if (protein) return DishRole.Protein;
            if (garnish) return DishRole.Garnish;

            if (Contains(t, "овощ", "рагу", "капуст", "гриб", "морков", "свекл",
                          "кабачк", "баклажан", "тыкв"))
                return DishRole.Garnish;

            return DishRole.Other;
        }

        private static bool Contains(string text, params string[] words)
        {
            foreach (var w in words) if (text.Contains(w)) return true;
            return false;
        }

        public static string RoleName(DishRole r)
        {
            switch (r)
            {
                case DishRole.Soup: return "Суп";
                case DishRole.Garnish: return "Гарнир";
                case DishRole.Protein: return "Белковое";
                case DishRole.Main: return "Основное";
                case DishRole.Salad: return "Салат";
                case DishRole.Porridge: return "Каша";
                case DishRole.Curd: return "Творожное";
                case DishRole.Bakery: return "Выпечка";
                case DishRole.Drink: return "Напиток";
                default: return "Другое";
            }
        }

        private static readonly HashSet<string> Allowed = new HashSet<string>
        {
            Key(DishRole.Soup, DishRole.Salad),
            Key(DishRole.Soup, DishRole.Bakery),
            Key(DishRole.Garnish, DishRole.Protein),
            Key(DishRole.Garnish, DishRole.Salad),
            Key(DishRole.Protein, DishRole.Salad),
            Key(DishRole.Salad, DishRole.Salad),
            Key(DishRole.Salad, DishRole.Bakery),
            Key(DishRole.Salad, DishRole.Main),
            Key(DishRole.Main, DishRole.Bakery),
            Key(DishRole.Porridge, DishRole.Curd),
            Key(DishRole.Porridge, DishRole.Bakery),
            Key(DishRole.Curd, DishRole.Bakery),
            Key(DishRole.Protein, DishRole.Bakery),
            Key(DishRole.Porridge, DishRole.Salad),
            Key(DishRole.Curd, DishRole.Salad)
        };

        private static string Key(DishRole a, DishRole b)
        {
            int x = (int)a, y = (int)b;
            return x < y ? x + "|" + y : y + "|" + x;
        }

        public static bool Compatible(DishRole a, DishRole b)
        {
            // Напиток совместим со всем
            if (a == DishRole.Drink || b == DishRole.Drink) return true;

            if (a == DishRole.Other || b == DishRole.Other) return true;
            if (a == b) return a == DishRole.Salad;
            return Allowed.Contains(Key(a, b));
        }

        public static bool AllCompatible(List<DishRole> roles)
        {
            if (roles == null) return true;
            for (int i = 0; i < roles.Count; i++)
                for (int j = i + 1; j < roles.Count; j++)
                    if (!Compatible(roles[i], roles[j])) return false;
            return true;
        }

        // Гарнир обязателен только если белковое блюдо БЕЗ гарнира внутри
        public static bool HasRequiredGarnish(List<DishRole> roles, string mealName, int mealsPerDay)
        {
            if (roles == null || roles.Count == 0) return true;

            bool isBreakfast = mealName != null && mealName.ToLower().Contains("завтрак");
            bool twoMeals = mealsPerDay <= 2;
            if (isBreakfast || twoMeals) return true;

            // Если есть самодостаточное блюдо (Main) — гарнир не нужен
            if (roles.Contains(DishRole.Main)) return true;

            bool hasProtein = roles.Contains(DishRole.Protein);
            if (!hasProtein) return true;

            return roles.Contains(DishRole.Garnish);
        }

        // Роль напитка
        public static bool IsDrink(string title)
        {
            if (string.IsNullOrEmpty(title)) return false;
            string t = title.ToLower();
            return Contains(t, "компот", "кисель", "морс", "чай", "кофе", "какао",
                             "сок", "лимонад", "квас", "смузи", "коктейль", "узвар",
                             "взвар", "сбитень", "отвар шиповника", "вода с лимоном",
                             "молоко с мёдом", "кефир с ягодами", "ряженка", "йогурт питьевой");
        }

        // Напиток совместим с любым блюдом
        public static bool CompatibleWithDrink(DishRole role)
        {
            return true;   // напиток не конфликтует ни с чем
        }

        public static bool IsHeavy(string title)
        {
            if (string.IsNullOrEmpty(title)) return false;
            string t = title.ToLower();
            foreach (var w in HeavyWords) if (t.Contains(w)) return true;
            return false;
        }

        public static bool IsLight(string title)
        {
            if (string.IsNullOrEmpty(title)) return false;
            string t = title.ToLower();
            foreach (var w in LightWords) if (t.Contains(w)) return true;
            return false;
        }

        // Все роли разрешены на завтрак включая тяжёлое мясо
        public static bool FitsMeal(DishRole role, string mealName, int mealsPerDay)
        {
            if (role == DishRole.Drink) return true;   // напиток к любому приёму
            if (role == DishRole.Other) return true;
            if (string.IsNullOrEmpty(mealName)) return true;
            string m = mealName.ToLower();
            bool twoMeals = mealsPerDay <= 2;

            if (m.Contains("завтрак"))
            {
                if (role == DishRole.Porridge || role == DishRole.Curd ||
                    role == DishRole.Bakery) return true;
                if (role == DishRole.Protein) return true;
                if (role == DishRole.Soup) return true;
                if (role == DishRole.Salad) return true;
                if (role == DishRole.Main) return true;
                if (role == DishRole.Garnish) return true;
                return twoMeals;
            }

            if (m.Contains("полдник") || m.Contains("перекус"))
                return role == DishRole.Curd || role == DishRole.Bakery ||
                       role == DishRole.Porridge || role == DishRole.Salad;

            if (m.Contains("обед"))
                return role == DishRole.Soup || role == DishRole.Main ||
                       role == DishRole.Garnish || role == DishRole.Protein ||
                       role == DishRole.Salad || role == DishRole.Bakery;

            if (m.Contains("ужин"))
            {
                if (twoMeals) return true;
                return role == DishRole.Main || role == DishRole.Garnish ||
                       role == DishRole.Protein || role == DishRole.Salad ||
                       role == DishRole.Curd || role == DishRole.Soup;
            }

            return true;
        }

        public static bool FitsMeal(DishRole role, string mealName)
        {
            return FitsMeal(role, mealName, 3);
        }

        // Тяжёлые блюда РАЗРЕШЕНЫ везде — проверяем только роль
        public static bool FitsMealStrict(Recipe r, string mealName, int mealsPerDay)
        {
            if (r == null) return false;
            var role = DetectRole(r.Title);
            return FitsMeal(role, mealName, mealsPerDay);
        }

        // Штраф за тяжесть на завтрак ОТКЛЮЧЁН
        public static double MorningPenalty(string title, string mealName, int mealsPerDay)
        {
            return 0;
        }

        // Вечером мягкий штраф — порция уменьшится отдельно
        // Вечером мягкий штраф только при 4+ приёмах пищи
        public static double EveningPenalty(string title, string mealName, int mealsPerDay)
        {
            if (string.IsNullOrEmpty(mealName)) return 0;
            if (!mealName.ToLower().Contains("ужин")) return 0;
            if (mealsPerDay <= 3) return 0;      // было <= 2

            if (IsHeavy(title)) return 12;
            if (IsLight(title)) return -6;
            return 0;
        }

        // Порции вечером уменьшаем только при 4+ приёмах
        public static double EveningPortionFactor(string title, string mealName, int mealsPerDay)
        {
            if (string.IsNullOrEmpty(mealName)) return 1.0;
            if (!mealName.ToLower().Contains("ужин")) return 1.0;
            if (mealsPerDay <= 3) return 1.0;    // было <= 2

            if (IsHeavy(title)) return 0.6;
            return 1.0;
        }

        // Бонус за классический завтрак
        public static double BreakfastBonus(string title, string mealName, int mealsPerDay)
        {
            if (string.IsNullOrEmpty(mealName)) return 0;
            if (!mealName.ToLower().Contains("завтрак")) return 0;
            if (mealsPerDay <= 2) return 0;

            string t = title.ToLower();
            if (Contains(t, "каша", "овсян", "манн", "гречневая каша", "пшен")) return -15;
            if (Contains(t, "суп молочный", "молочный суп")) return -14;
            if (Contains(t, "омлет", "яичниц", "яичная кашка", "драчена")) return -12;
            if (Contains(t, "сырник", "творог", "запеканк")) return -12;
            if (Contains(t, "блин", "оладь")) return -8;
            return 0;
        }
    }
}