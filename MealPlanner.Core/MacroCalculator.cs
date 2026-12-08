using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public class MacroTargets
    {
        public double Calories { get; set; }
        public double Proteins { get; set; }
        public double Fats { get; set; }
        public double Carbs { get; set; }
        public double PerPersonCalories { get; set; }
        public int PeopleCount { get; set; }
        public int ChildCount { get; set; }

        // Для отображения в профиле
        public double BasalMetabolicRate { get; set; }
        public string FormulaUsed { get; set; }
    }

    public static class MacroCalculator
    {
        // Классические множители активности для Harris-Benedict
        private static double ActivityMult(ActivityLevel a)
        {
            switch (a)
            {
                case ActivityLevel.Sedentary: return 1.2;
                case ActivityLevel.Light: return 1.375;
                case ActivityLevel.Moderate: return 1.55;
                case ActivityLevel.Active: return 1.725;
                case ActivityLevel.VeryActive: return 1.9;
                default: return 1.375;
            }
        }

        // HARRIS-BENEDICT, ревизия Roza & Shizgal (1984)
        // Самая используемая формула в европейской практике
        private static double HarrisBenedictRevised(double weight, double height, int age, bool male)
        {
            if (male)
                return 88.362 + (13.397 * weight) + (4.799 * height) - (5.677 * age);
            else
                return 447.593 + (9.247 * weight) + (3.098 * height) - (4.330 * age);
        }

        // SCHOFIELD (WHO) для детей и подростков — по весу
        private static double SchofieldBmr(double weight, int age, bool male)
        {
            if (age < 3)
                return male ? (59.512 * weight - 30.4) : (58.317 * weight - 31.1);
            if (age < 10)
                return male ? (22.706 * weight + 504.3) : (20.315 * weight + 485.9);
            if (age < 18)
                return male ? (17.686 * weight + 658.2) : (13.384 * weight + 692.6);
            // 18+ fallback если рост не указан
            return male ? (15.057 * weight + 692.2) : (14.818 * weight + 486.6);
        }

        // БЖУ для детей
        private static void ChildMacroPct(int age, out double p, out double f, out double c)
        {
            if (age < 4) { p = 0.13; f = 0.35; c = 0.52; }
            else if (age < 9) { p = 0.15; f = 0.30; c = 0.55; }
            else if (age < 14) { p = 0.17; f = 0.28; c = 0.55; }
            else { p = 0.18; f = 0.27; c = 0.55; }
        }

        public static MacroTargets CalculateForOne(int age, double weight, double height,
            Gender gender, ActivityLevel activity, Goal goal, bool isChild, DietType diet)
        {
            if (age <= 0 || weight <= 0) return new MacroTargets();

            bool male = gender == Gender.Male;
            bool useChildFormula = isChild || age < 18;

            double bmr;
            string formula;

            if (useChildFormula)
            {
                bmr = SchofieldBmr(weight, age, male);
                formula = "Schofield (WHO)";
            }
            else if (height > 0)
            {
                bmr = HarrisBenedictRevised(weight, height, age, male);
                formula = "Harris–Benedict (1984)";
            }
            else
            {
                // рост не указан — fallback на Schofield по весу
                bmr = SchofieldBmr(weight, age, male);
                formula = "Schofield (WHO)";
            }

            double calories = bmr * ActivityMult(activity);

            if (!useChildFormula)
            {
                if (goal == Goal.LoseWeight) calories *= 0.85;
                else if (goal == Goal.GainWeight) calories *= 1.15;
            }
            else
            {
                if (goal == Goal.GainWeight) calories *= 1.08;
            }

            double pp, fp, cp;
            if (useChildFormula)
            {
                ChildMacroPct(age, out pp, out fp, out cp);
            }
            else
            {
                switch (goal)
                {
                    case Goal.LoseWeight: pp = 0.35; fp = 0.30; cp = 0.35; break;
                    case Goal.GainWeight: pp = 0.30; fp = 0.25; cp = 0.45; break;
                    default: pp = 0.25; fp = 0.30; cp = 0.45; break;
                }
                if (diet == DietType.LowCarb) { pp = 0.40; fp = 0.40; cp = 0.20; }
                else if (diet == DietType.HighProtein) { pp = 0.40; fp = 0.25; cp = 0.35; }
            }

            return new MacroTargets
            {
                Calories = Math.Round(calories),
                Proteins = Math.Round(calories * pp / 4.0),
                Fats = Math.Round(calories * fp / 9.0),
                Carbs = Math.Round(calories * cp / 4.0),
                PerPersonCalories = Math.Round(calories),
                PeopleCount = 1,
                ChildCount = useChildFormula ? 1 : 0,
                BasalMetabolicRate = Math.Round(bmr),
                FormulaUsed = formula
            };
        }

        public static MacroTargets CalculateDaily(UserProfile profile)
        {
            profile.EnsureFamily();

            var total = new MacroTargets();
            var family = profile.Family;

            if (family == null || family.Count == 0)
            {
                return CalculateForOne(profile.Age, profile.WeightKg, profile.HeightCm,
                    profile.Gender, profile.Activity, profile.Goal,
                    profile.Age < 18, profile.Diet);
            }

            int people = 0, children = 0;
            double bmrSum = 0;
            string mainFormula = "";

            foreach (var m in family)
            {
                if (!m.IsValid) continue;
                var one = CalculateForOne(m.Age, m.WeightKg, m.HeightCm, m.Gender,
                    m.Activity, m.Goal, m.IsChild, m.Diet);
                total.Calories += one.Calories;
                total.Proteins += one.Proteins;
                total.Fats += one.Fats;
                total.Carbs += one.Carbs;
                bmrSum += one.BasalMetabolicRate;
                if (m.IsPrimary) mainFormula = one.FormulaUsed;
                people++;
                if (m.IsChild || m.Age < 18) children++;
            }

            total.PeopleCount = people > 0 ? people : 1;
            total.ChildCount = children;
            total.PerPersonCalories = people > 0 ? Math.Round(total.Calories / people) : 0;
            total.Calories = Math.Round(total.Calories);
            total.Proteins = Math.Round(total.Proteins);
            total.Fats = Math.Round(total.Fats);
            total.Carbs = Math.Round(total.Carbs);
            total.BasalMetabolicRate = Math.Round(bmrSum);
            total.FormulaUsed = mainFormula;
            return total;
        }

        public static MacroTargets ForMeal(MacroTargets daily, double mealCalories)
        {
            double ratio = daily.Calories > 0 ? mealCalories / daily.Calories : 0;
            return new MacroTargets
            {
                Calories = Math.Round(mealCalories),
                Proteins = Math.Round(daily.Proteins * ratio),
                Fats = Math.Round(daily.Fats * ratio),
                Carbs = Math.Round(daily.Carbs * ratio),
                PerPersonCalories = daily.PerPersonCalories,
                PeopleCount = daily.PeopleCount,
                ChildCount = daily.ChildCount,
                BasalMetabolicRate = daily.BasalMetabolicRate,
                FormulaUsed = daily.FormulaUsed
            };
        }
    }
}