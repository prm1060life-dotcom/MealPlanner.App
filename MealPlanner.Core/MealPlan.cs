using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public class MealDish
    {
        public Recipe Recipe { get; set; }
        public double Portion { get; set; } = 1.0;

        public double Calories { get { return Recipe != null ? Recipe.Calories * Portion : 0; } }
        public double Proteins { get { return Recipe != null ? Recipe.Proteins * Portion : 0; } }
        public double Fats { get { return Recipe != null ? Recipe.Fats * Portion : 0; } }
        public double Carbs { get { return Recipe != null ? Recipe.Carbs * Portion : 0; } }
    }

    public class PlannedMeal
    {
        public string MealName { get; set; }
        public List<MealDish> Dishes { get; set; } = new List<MealDish>();
        public double TargetCalories { get; set; }
        public decimal EstimatedCost { get; set; }

        // Приём содержит любимые блюда -> не пересобирается автоматически
        public bool IsFavorite { get; set; }

        public double Calories { get { double s = 0; foreach (var d in Dishes) s += d.Calories; return s; } }
        public double Proteins { get { double s = 0; foreach (var d in Dishes) s += d.Proteins; return s; } }
        public double Fats { get { double s = 0; foreach (var d in Dishes) s += d.Fats; return s; } }
        public double Carbs { get { double s = 0; foreach (var d in Dishes) s += d.Carbs; return s; } }
    }

    public class DayPlan
    {
        public DateTime Date { get; set; }
        public List<PlannedMeal> Meals { get; set; } = new List<PlannedMeal>();

        public double TotalCalories { get { double s = 0; foreach (var m in Meals) s += m.Calories; return s; } }
        public double TotalProteins { get { double s = 0; foreach (var m in Meals) s += m.Proteins; return s; } }
        public double TotalFats { get { double s = 0; foreach (var m in Meals) s += m.Fats; return s; } }
        public double TotalCarbs { get { double s = 0; foreach (var m in Meals) s += m.Carbs; return s; } }
    }
}