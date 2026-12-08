using System;
using System.Collections.Generic;
using System.Linq;

namespace MealPlanner.Core
{
    public class CoverageResult
    {
        public double TotalGrams { get; set; }
        public double FromPantryGrams { get; set; }
        public int MissingPositions { get; set; }
        public List<string> MissingNames { get; set; } = new List<string>();

        public double Percent
        {
            get { return TotalGrams > 0 ? FromPantryGrams / TotalGrams * 100.0 : 0; }
        }

        public bool MeetsTarget(double targetPercent)
        {
            return Percent >= targetPercent - 0.5;
        }

        public string Text
        {
            get
            {
                return Percent.ToString("F0") + "% из дома" +
                       (MissingPositions > 0 ? " · докупить " + MissingPositions : "");
            }
        }
    }

    public static class PantryCoverageCalculator
    {
        public static CoverageResult ForRecipe(Recipe r, double portion,
            Dictionary<string, double> pantry)
        {
            var res = new CoverageResult();
            if (r == null || r.Ingredients == null) return res;
            if (pantry == null) pantry = new Dictionary<string, double>();

            foreach (var ing in r.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                if (ing.IsOptional) continue;

                double need = ing.AmountGrams * portion;
                if (need <= 0) continue;

                string canon = IngredientNormalizer.Normalize(ing.ProductName);
                double have = ProductSubstitutes.AvailableWithSubstitutes(canon, pantry);

                res.TotalGrams += need;
                double used = Math.Min(need, have);
                res.FromPantryGrams += used;

                if (have < need - 0.5)
                {
                    res.MissingPositions++;
                    res.MissingNames.Add(IngredientNormalizer.DisplayName(ing.ProductName));
                }
            }
            return res;
        }

        public static CoverageResult ForMeal(PlannedMeal meal, Dictionary<string, double> pantry)
        {
            var res = new CoverageResult();
            if (meal == null || meal.Dishes == null) return res;

            foreach (var d in meal.Dishes)
            {
                if (d.Recipe == null) continue;
                var one = ForRecipe(d.Recipe, d.Portion, pantry);
                res.TotalGrams += one.TotalGrams;
                res.FromPantryGrams += one.FromPantryGrams;
                res.MissingPositions += one.MissingPositions;
                foreach (var n in one.MissingNames)
                    if (!res.MissingNames.Contains(n)) res.MissingNames.Add(n);
            }
            return res;
        }

        public static CoverageResult ForDay(DayPlan day, Dictionary<string, double> pantry)
        {
            var res = new CoverageResult();
            if (day == null || day.Meals == null) return res;

            foreach (var m in day.Meals)
            {
                var one = ForMeal(m, pantry);
                res.TotalGrams += one.TotalGrams;
                res.FromPantryGrams += one.FromPantryGrams;
                res.MissingPositions += one.MissingPositions;
                foreach (var n in one.MissingNames)
                    if (!res.MissingNames.Contains(n)) res.MissingNames.Add(n);
            }
            return res;
        }

        public static CoverageResult ForPlan(List<DayPlan> plan, int days,
            Dictionary<string, double> pantry)
        {
            var res = new CoverageResult();
            if (plan == null) return res;

            var remaining = pantry != null
                ? new Dictionary<string, double>(pantry)
                : new Dictionary<string, double>();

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
                            if (ing.IsOptional) continue;

                            double need = ing.AmountGrams * dish.Portion;
                            if (need <= 0) continue;

                            string canon = IngredientNormalizer.Normalize(ing.ProductName);
                            double have = ProductSubstitutes.AvailableWithSubstitutes(canon, remaining);

                            res.TotalGrams += need;
                            double used = Math.Min(need, have);
                            res.FromPantryGrams += used;

                            if (used > 0) ProductSubstitutes.Consume(canon, used, remaining);

                            if (have < need - 0.5)
                            {
                                res.MissingPositions++;
                                string name = IngredientNormalizer.DisplayName(ing.ProductName);
                                if (!res.MissingNames.Contains(name)) res.MissingNames.Add(name);
                            }
                        }
                    }
                }
            }
            return res;
        }

        public static double UrgencyBonus(Recipe r, List<PantryItem> pantryItems)
        {
            if (r == null || r.Ingredients == null || pantryItems == null) return 0;

            double bonus = 0;
            foreach (var ing in r.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                string canon = IngredientNormalizer.Normalize(ing.ProductName);

                foreach (var item in pantryItems)
                {
                    if (item == null || item.AmountGrams <= 0 || item.IsExpired) continue;

                    string itemCanon = !string.IsNullOrEmpty(item.Canonical)
                        ? item.Canonical
                        : IngredientNormalizer.Normalize(item.Name);
                    if (itemCanon != canon) continue;

                    int d = item.DaysLeft;
                    if (d == 0) bonus += 60;
                    else if (d == 1) bonus += 45;
                    else if (d <= 2) bonus += 30;
                    else if (d <= 3) bonus += 20;
                    else if (d <= 5) bonus += 12;
                    else if (d <= 7) bonus += 6;
                    else bonus += 3;

                    break;
                }
            }
            return bonus;
        }

        public static int MinDaysLeft(Recipe r, List<PantryItem> pantryItems)
        {
            if (r == null || r.Ingredients == null || pantryItems == null) return 9999;

            int min = 9999;
            foreach (var ing in r.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                string canon = IngredientNormalizer.Normalize(ing.ProductName);

                foreach (var item in pantryItems)
                {
                    if (item == null || item.AmountGrams <= 0 || item.IsExpired) continue;
                    string ic = !string.IsNullOrEmpty(item.Canonical)
                        ? item.Canonical
                        : IngredientNormalizer.Normalize(item.Name);
                    if (ic != canon) continue;
                    if (item.DaysLeft < min) min = item.DaysLeft;
                }
            }
            return min;
        }

        public static bool HasLeftovers(UserProfile profile)
        {
            if (profile == null || profile.Leftovers == null) return false;
            foreach (var l in profile.Leftovers)
                if (l != null && l.IsFresh) return true;
            return false;
        }

        public static List<LeftoverItem> FreshLeftovers(UserProfile profile)
        {
            if (profile == null || profile.Leftovers == null) return new List<LeftoverItem>();
            return LeftoverHelper.Available(profile.Leftovers);
        }

        public static bool IsPantryReady(UserProfile profile)
        {
            if (profile == null || profile.Pantry == null) return false;
            int meaningful = 0;
            double totalGrams = 0;
            foreach (var p in profile.Pantry)
            {
                if (p == null || p.AmountGrams <= 0 || p.IsExpired) continue;
                meaningful++;
                totalGrams += p.AmountGrams;
            }
            return meaningful >= 5 && totalGrams >= 1000;
        }

        public static string PantrySummary(UserProfile profile)
        {
            if (profile == null || profile.Pantry == null) return "Кладовка пуста";
            int count = 0;
            double kg = 0;
            int expiring = 0;
            int expired = 0;
            foreach (var p in profile.Pantry)
            {
                if (p == null || p.AmountGrams <= 0) continue;
                if (p.IsExpired) { expired++; continue; }
                count++;
                kg += p.AmountGrams / 1000.0;
                if (p.IsExpiringSoon) expiring++;
            }
            if (count == 0) return "Кладовка пуста";
            string t = count + " позиций · " + kg.ToString("F1") + " кг";
            if (expiring > 0) t += " · ⚠️ " + expiring + " истекает";
            if (expired > 0) t += " · ⛔ " + expired + " испорчено";
            return t;
        }
    }
}