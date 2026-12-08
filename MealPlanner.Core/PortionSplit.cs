using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public class MemberPortion
    {
        public string MemberName { get; set; }
        public bool IsChild { get; set; }
        public double Portions { get; set; }
        public double Calories { get; set; }
        public double Proteins { get; set; }
        public double Fats { get; set; }
        public double Carbs { get; set; }
        public double DailyCalories { get; set; }
        public double SharePercent { get; set; }

        public string Icon
        {
            get { return IsChild ? "👶" : "🧑"; }
        }

        public string PortionsText
        {
            get { return Portions.ToString("0.##") + " пор."; }
        }

        public string Line
        {
            get
            {
                return Icon + " " + MemberName + ": " + Portions.ToString("0.##") +
                       " пор. · " + Calories.ToString("F0") + " ккал";
            }
        }

        public string DetailedLine
        {
            get
            {
                return Icon + " " + MemberName + " (" + SharePercent.ToString("F0") + "%): " +
                       Portions.ToString("0.##") + " пор. · " + Calories.ToString("F0") +
                       " ккал · Б " + Proteins.ToString("F0") +
                       " Ж " + Fats.ToString("F0") + " У " + Carbs.ToString("F0");
            }
        }
    }

    public class MealSplit
    {
        public List<MemberMealTotal> Members { get; set; } = new List<MemberMealTotal>();
        public double TotalCalories { get; set; }
        public bool HasFamily { get { return Members != null && Members.Count > 1; } }
    }

    public class MemberMealTotal
    {
        public string MemberName { get; set; }
        public bool IsChild { get; set; }
        public double Calories { get; set; }
        public double Proteins { get; set; }
        public double Fats { get; set; }
        public double Carbs { get; set; }
        public double SharePercent { get; set; }
        public List<MemberPortion> Dishes { get; set; } = new List<MemberPortion>();

        public string Icon { get { return IsChild ? "👶" : "🧑"; } }

        public string Summary
        {
            get
            {
                return Icon + " " + MemberName + ": " + Calories.ToString("F0") +
                       " ккал · Б " + Proteins.ToString("F0") +
                       " Ж " + Fats.ToString("F0") + " У " + Carbs.ToString("F0");
            }
        }
    }

    public static class PortionSplitter
    {
        private static double RoundQuarter(double v)
        {
            if (v <= 0) return 0;
            double r = Math.Round(v * 4.0) / 4.0;
            return r < 0.25 ? 0.25 : r;
        }

        public static List<MemberPortion> SplitDish(MealDish dish, UserProfile profile)
        {
            var result = new List<MemberPortion>();
            if (dish == null || dish.Recipe == null) return result;

            profile.EnsureFamily();
            var family = profile.Family;

            var kcalList = new List<double>();
            double totalKcal = 0;
            var valid = new List<FamilyMember>();

            if (family != null && family.Count > 0)
            {
                foreach (var m in family)
                {
                    if (!m.IsValid) continue;
                    var one = MacroCalculator.CalculateForOne(m.Age, m.WeightKg, m.HeightCm,
                        m.Gender, m.Activity, m.Goal, m.IsChild, m.Diet);
                    kcalList.Add(one.Calories);
                    totalKcal += one.Calories;
                    valid.Add(m);
                }
            }

            if (valid.Count == 0 || totalKcal <= 0)
            {
                result.Add(new MemberPortion
                {
                    MemberName = "Я",
                    IsChild = profile.Age > 0 && profile.Age < 18,
                    Portions = dish.Portion,
                    Calories = dish.Calories,
                    Proteins = dish.Proteins,
                    Fats = dish.Fats,
                    Carbs = dish.Carbs,
                    DailyCalories = 0,
                    SharePercent = 100
                });
                return result;
            }

            for (int i = 0; i < valid.Count; i++)
            {
                var m = valid[i];
                double share = kcalList[i] / totalKcal;
                double portions = RoundQuarter(dish.Portion * share);

                result.Add(new MemberPortion
                {
                    MemberName = m.DisplayName,
                    IsChild = m.IsChild || m.Age < 18,
                    Portions = portions,
                    Calories = dish.Recipe.Calories * portions,
                    Proteins = dish.Recipe.Proteins * portions,
                    Fats = dish.Recipe.Fats * portions,
                    Carbs = dish.Recipe.Carbs * portions,
                    DailyCalories = kcalList[i],
                    SharePercent = share * 100
                });
            }

            return result;
        }

        public static MealSplit SplitMeal(PlannedMeal meal, UserProfile profile)
        {
            var split = new MealSplit();
            if (meal == null || meal.Dishes == null) return split;

            profile.EnsureFamily();
            var family = profile.Family;

            var kcalList = new List<double>();
            double totalKcal = 0;
            var valid = new List<FamilyMember>();

            if (family != null)
            {
                foreach (var m in family)
                {
                    if (!m.IsValid) continue;
                    var one = MacroCalculator.CalculateForOne(m.Age, m.WeightKg, m.HeightCm,
                        m.Gender, m.Activity, m.Goal, m.IsChild, m.Diet);
                    kcalList.Add(one.Calories);
                    totalKcal += one.Calories;
                    valid.Add(m);
                }
            }

            if (valid.Count == 0 || totalKcal <= 0)
            {
                var solo = new MemberMealTotal
                {
                    MemberName = "Я",
                    IsChild = profile.Age > 0 && profile.Age < 18,
                    Calories = meal.Calories,
                    Proteins = meal.Proteins,
                    Fats = meal.Fats,
                    Carbs = meal.Carbs,
                    SharePercent = 100
                };
                foreach (var d in meal.Dishes)
                {
                    if (d.Recipe == null) continue;
                    solo.Dishes.Add(new MemberPortion
                    {
                        MemberName = "Я",
                        Portions = d.Portion,
                        Calories = d.Calories,
                        Proteins = d.Proteins,
                        Fats = d.Fats,
                        Carbs = d.Carbs,
                        SharePercent = 100
                    });
                }
                split.Members.Add(solo);
                split.TotalCalories = meal.Calories;
                return split;
            }

            for (int i = 0; i < valid.Count; i++)
            {
                var m = valid[i];
                double share = kcalList[i] / totalKcal;

                var mt = new MemberMealTotal
                {
                    MemberName = m.DisplayName,
                    IsChild = m.IsChild || m.Age < 18,
                    SharePercent = share * 100
                };

                foreach (var d in meal.Dishes)
                {
                    if (d.Recipe == null) continue;
                    double portions = RoundQuarter(d.Portion * share);
                    var mp = new MemberPortion
                    {
                        MemberName = m.DisplayName,
                        IsChild = mt.IsChild,
                        Portions = portions,
                        Calories = d.Recipe.Calories * portions,
                        Proteins = d.Recipe.Proteins * portions,
                        Fats = d.Recipe.Fats * portions,
                        Carbs = d.Recipe.Carbs * portions,
                        DailyCalories = kcalList[i],
                        SharePercent = share * 100
                    };
                    mt.Dishes.Add(mp);
                    mt.Calories += mp.Calories;
                    mt.Proteins += mp.Proteins;
                    mt.Fats += mp.Fats;
                    mt.Carbs += mp.Carbs;
                }

                split.Members.Add(mt);
                split.TotalCalories += mt.Calories;
            }

            return split;
        }

        public static double TotalPortionsToCook(MealDish dish, UserProfile profile)
        {
            var parts = SplitDish(dish, profile);
            double sum = 0;
            foreach (var p in parts) sum += p.Portions;
            return sum;
        }

        public static string DishBreakdownText(MealDish dish, UserProfile profile)
        {
            var parts = SplitDish(dish, profile);
            if (parts.Count <= 1) return "";

            var lines = new List<string>();
            lines.Add("Кому сколько:");
            foreach (var p in parts) lines.Add("• " + p.Line);

            double total = 0;
            foreach (var p in parts) total += p.Portions;
            lines.Add("");
            lines.Add("Готовить всего: " + total.ToString("0.##") + " порции");
            return string.Join("\n", lines);
        }
    }
}