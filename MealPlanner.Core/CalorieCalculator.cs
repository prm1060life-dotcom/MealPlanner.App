using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public static class CalorieCalculator
    {
        public static string[] GetMealNames(int mealsPerDay)
        {
            switch (mealsPerDay)
            {
                case 2: return new[] { "Завтрак", "Ужин" };
                case 4: return new[] { "Завтрак", "Обед", "Полдник", "Ужин" };
                case 5: return new[] { "Завтрак", "Перекус", "Обед", "Полдник", "Ужин" };
                default: return new[] { "Завтрак", "Обед", "Ужин" };
            }
        }

        // Ориентировочные доли — стартовая точка, не жёсткое правило
        public static double[] DistributeByMeals(double dailyCalories, int mealsPerDay)
        {
            double[] ratios;
            switch (mealsPerDay)
            {
                case 2: ratios = new[] { 0.45, 0.55 }; break;
                case 4: ratios = new[] { 0.25, 0.35, 0.15, 0.25 }; break;
                case 5: ratios = new[] { 0.22, 0.10, 0.33, 0.13, 0.22 }; break;
                default: ratios = new[] { 0.28, 0.38, 0.34 }; break;
            }
            var result = new double[ratios.Length];
            for (int i = 0; i < ratios.Length; i++)
                result[i] = Math.Round(dailyCalories * ratios[i]);
            return result;
        }

        // Минимум калорий на приём — гибкая нижняя граница
        public static double[] MinPerMeal(double dailyCalories, int mealsPerDay)
        {
            double[] ratios;
            switch (mealsPerDay)
            {
                case 2: ratios = new[] { 0.30, 0.35 }; break;
                case 4: ratios = new[] { 0.15, 0.22, 0.08, 0.15 }; break;
                case 5: ratios = new[] { 0.12, 0.05, 0.20, 0.06, 0.12 }; break;
                default: ratios = new[] { 0.18, 0.25, 0.18 }; break;
            }
            var result = new double[ratios.Length];
            for (int i = 0; i < ratios.Length; i++)
                result[i] = Math.Round(dailyCalories * ratios[i]);
            return result;
        }

        // Максимум калорий на приём — гибкая верхняя граница
        public static double[] MaxPerMeal(double dailyCalories, int mealsPerDay)
        {
            double[] ratios;
            switch (mealsPerDay)
            {
                case 2: ratios = new[] { 0.65, 0.70 }; break;
                case 4: ratios = new[] { 0.40, 0.48, 0.25, 0.40 }; break;
                case 5: ratios = new[] { 0.35, 0.20, 0.45, 0.22, 0.35 }; break;
                default: ratios = new[] { 0.45, 0.50, 0.45 }; break;
            }
            var result = new double[ratios.Length];
            for (int i = 0; i < ratios.Length; i++)
                result[i] = Math.Round(dailyCalories * ratios[i]);
            return result;
        }

        public static double[] RedistributeRemaining(double dailyTarget, double[] alreadyEaten,
            int totalMeals, int fromIndex)
        {
            double used = 0;
            for (int i = 0; i < fromIndex && i < alreadyEaten.Length; i++)
                used += alreadyEaten[i];

            double left = dailyTarget - used;
            if (left < 100) left = 100;

            int remaining = totalMeals - fromIndex;
            if (remaining <= 0) return new double[0];

            var baseRatios = DistributeByMeals(dailyTarget, totalMeals);
            double sumRest = 0;
            for (int i = fromIndex; i < totalMeals; i++) sumRest += baseRatios[i];

            var result = new double[remaining];
            for (int i = 0; i < remaining; i++)
            {
                double share = sumRest > 0 ? baseRatios[fromIndex + i] / sumRest : 1.0 / remaining;
                result[i] = Math.Round(left * share);
            }
            return result;
        }
    }
}