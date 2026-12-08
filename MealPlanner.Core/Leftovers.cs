using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    // Готовое блюдо, отложенное на потом
    public class LeftoverItem
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        public int RecipeId { get; set; }
        public string Title { get; set; }
        public double Portions { get; set; }
        public DateTime CookedAt { get; set; }
        public DateTime ExpiresAt { get; set; }
        public StoragePlace Place { get; set; } = StoragePlace.Fridge;

        public double CaloriesPerPortion { get; set; }
        public double ProteinsPerPortion { get; set; }
        public double FatsPerPortion { get; set; }
        public double CarbsPerPortion { get; set; }

        public int DaysLeft
        {
            get { return (int)(ExpiresAt.Date - DateTime.Today).TotalDays; }
        }

        public bool IsExpired { get { return DaysLeft < 0; } }
        public bool IsFresh { get { return !IsExpired && Portions > 0.01; } }

        public string StatusText
        {
            get
            {
                if (IsExpired) return "⛔ испорчено";
                if (DaysLeft == 0) return "🔴 съесть сегодня";
                if (DaysLeft == 1) return "🟠 ещё 1 день";
                return "❄️ ещё " + DaysLeft + " дн.";
            }
        }

        public string Summary
        {
            get
            {
                return Title + " · " + Portions.ToString("0.##") + " пор. · " + StatusText;
            }
        }
    }

    // Сохранённый шаблон недели
    public class WeekTemplate
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        public string Name { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // Список Id рецептов по дням и приёмам: [день][приём] = список Id
        public List<List<List<int>>> Structure { get; set; } = new List<List<List<int>>>();

        // Порции соответственно
        public List<List<List<double>>> Portions { get; set; } = new List<List<List<double>>>();

        public int DaysCount { get { return Structure != null ? Structure.Count : 0; } }

        public string Summary
        {
            get { return Name + " · " + DaysCount + " дн. · создано " + CreatedAt.ToString("dd.MM.yyyy"); }
        }
    }

    public static class LeftoverHelper
    {
        // Создать остаток из приготовленного блюда
        public static LeftoverItem Create(CookedDish cooked, Recipe recipe, double portionsToStore, StoragePlace place)
        {
            // FSIS: готовые остатки 3-4 дня в холодильнике, 2-3 месяца в морозилке
            int days = place == StoragePlace.Freezer ? 90 : 4;

            return new LeftoverItem
            {
                RecipeId = recipe.Id,
                Title = recipe.Title,
                Portions = portionsToStore,
                CookedAt = cooked.CookedAt,
                ExpiresAt = cooked.CookedAt.Date.AddDays(days),
                Place = place,
                CaloriesPerPortion = recipe.Calories,
                ProteinsPerPortion = recipe.Proteins,
                FatsPerPortion = recipe.Fats,
                CarbsPerPortion = recipe.Carbs
            };
        }

        public static List<LeftoverItem> Available(List<LeftoverItem> leftovers)
        {
            var list = new List<LeftoverItem>();
            if (leftovers == null) return list;
            foreach (var l in leftovers)
                if (l.IsFresh) list.Add(l);
            list.Sort((a, b) => a.DaysLeft.CompareTo(b.DaysLeft));
            return list;
        }

        // Съесть часть остатка
        public static void Consume(LeftoverItem item, double portions)
        {
            if (item == null) return;
            item.Portions -= portions;
            if (item.Portions < 0.01) item.Portions = 0;
        }

        public static double TotalCalories(List<LeftoverItem> leftovers)
        {
            if (leftovers == null) return 0;
            double sum = 0;
            foreach (var l in leftovers)
                if (l.IsFresh) sum += l.CaloriesPerPortion * l.Portions;
            return sum;
        }
    }

    public static class WeekTemplateHelper
    {
        // Сохранить план как шаблон
        public static WeekTemplate FromPlan(List<DayPlan> plan, string name, int days)
        {
            var t = new WeekTemplate { Name = name };
            int n = Math.Min(days, plan.Count);

            for (int d = 0; d < n; d++)
            {
                var dayIds = new List<List<int>>();
                var dayPortions = new List<List<double>>();

                foreach (var meal in plan[d].Meals)
                {
                    var ids = new List<int>();
                    var portions = new List<double>();
                    foreach (var dish in meal.Dishes)
                    {
                        if (dish.Recipe == null) continue;
                        ids.Add(dish.Recipe.Id);
                        portions.Add(dish.Portion);
                    }
                    dayIds.Add(ids);
                    dayPortions.Add(portions);
                }
                t.Structure.Add(dayIds);
                t.Portions.Add(dayPortions);
            }
            return t;
        }

        // Применить шаблон к плану
        public static void ApplyTo(WeekTemplate template, List<DayPlan> plan, List<Recipe> allRecipes)
        {
            if (template == null || template.Structure == null || plan == null) return;

            var byId = new Dictionary<int, Recipe>();
            foreach (var r in allRecipes)
                if (!byId.ContainsKey(r.Id)) byId[r.Id] = r;

            int days = Math.Min(template.DaysCount, plan.Count);
            for (int d = 0; d < days; d++)
            {
                var dayStructure = template.Structure[d];
                var dayPortions = d < template.Portions.Count ? template.Portions[d] : null;

                int meals = Math.Min(dayStructure.Count, plan[d].Meals.Count);
                for (int m = 0; m < meals; m++)
                {
                    var dishes = new List<MealDish>();
                    var ids = dayStructure[m];
                    var portions = dayPortions != null && m < dayPortions.Count ? dayPortions[m] : null;

                    for (int i = 0; i < ids.Count; i++)
                    {
                        Recipe r;
                        if (!byId.TryGetValue(ids[i], out r)) continue;
                        double p = portions != null && i < portions.Count ? portions[i] : 1.0;
                        dishes.Add(new MealDish { Recipe = r, Portion = p });
                    }
                    if (dishes.Count > 0)
                        plan[d].Meals[m].Dishes = dishes;
                }
            }
        }
    }
}