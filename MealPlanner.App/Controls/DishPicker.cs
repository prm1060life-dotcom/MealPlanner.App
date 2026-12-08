using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;
using MealPlanner.Services;

namespace MealPlanner.App.Controls
{
    public static class DishPicker
    {
        private class Candidate
        {
            public Recipe Recipe;
            public double Portion;
            public double Score;
            public double Coverage;
            public int DaysToExpiry;
        }

        public static async Task PickAsync(Page page, DayPlan day, int mealIndex, int dishIndex,
            UserProfile profile, MenuPlanner planner, ProfileStorage storage, Action onDone)
        {
            var meal = day.Meals[mealIndex];
            var oldDish = meal.Dishes[dishIndex];
            if (oldDish.Recipe == null) return;

            var recipes = RecipeRepository.GetAll();
            var suitable = recipes.Where(r => planner.IsSuitable(r, profile)).ToList();
            if (suitable.Count == 0)
            {
                await page.DisplayAlert("Нет рецептов", AppTexts.ErrNoRecipes, "OK");
                return;
            }

            // === ШАГ 1: выбор типа блюда ===
            var roleCounts = new Dictionary<DishRole, int>();
            foreach (var r in suitable)
            {
                var role = DishCompatibility.DetectRole(r.Title);
                if (!roleCounts.ContainsKey(role)) roleCounts[role] = 0;
                roleCounts[role]++;
            }

            var typeOptions = new List<string>();
            var typeRoles = new List<DishRole>();
            typeOptions.Add("🎯 Любой тип (лучшие по составу)");
            typeRoles.Add(DishRole.Other);

            var order = new[]
            {
                DishRole.Soup, DishRole.Main, DishRole.Protein, DishRole.Garnish,
                DishRole.Salad, DishRole.Porridge, DishRole.Curd, DishRole.Bakery, DishRole.Drink
            };

            foreach (var role in order)
            {
                int cnt;
                if (!roleCounts.TryGetValue(role, out cnt) || cnt == 0) continue;
                typeOptions.Add(RoleIcon(role) + " " + DishCompatibility.RoleName(role) + " (" + cnt + ")");
                typeRoles.Add(role);
            }

            string typePick = await page.DisplayActionSheet(
                "Какое блюдо поставить вместо «" + oldDish.Recipe.Title + "»?",
                "Отмена", null, typeOptions.ToArray());

            if (typePick == null || typePick == "Отмена") return;

            int typeIdx = typeOptions.IndexOf(typePick);
            if (typeIdx < 0) return;
            DishRole wantedRole = typeRoles[typeIdx];
            bool anyType = typeIdx == 0;

            // === ШАГ 2: формируем кандидатов ===
            var pantryDict = profile.UsePantry ? PantryHelper.ToDict(profile.Pantry)
                                              : new Dictionary<string, double>();
            double need = meal.TargetCalories;
            double otherKcal = 0;
            var otherRoles = new List<DishRole>();
            var usedInMeal = new HashSet<int>();

            for (int i = 0; i < meal.Dishes.Count; i++)
            {
                var d = meal.Dishes[i];
                if (d.Recipe == null) continue;
                usedInMeal.Add(d.Recipe.Id);
                if (i != dishIndex)
                {
                    otherKcal += d.Calories;
                    otherRoles.Add(DishCompatibility.DetectRole(d.Recipe.Title));
                }
            }
            need = Math.Max(50, need - otherKcal);

            var dayUsed = new HashSet<int>();
            for (int m = 0; m < day.Meals.Count; m++)
            {
                if (m == mealIndex) continue;
                foreach (var d in day.Meals[m].Dishes)
                    if (d.Recipe != null) dayUsed.Add(d.Recipe.Id);
            }

            var favs = profile.FavoriteRecipeIds != null
                ? new HashSet<int>(profile.FavoriteRecipeIds) : new HashSet<int>();
            var taste = FamilyHelper.MergeTastes(profile.Family, profile.Taste);
            var favSigs = RecipeSimilarity.BuildFavoriteSignatures(profile.FavoriteRecipeIds, recipes);

            var candidates = new List<Candidate>();

            foreach (var r in suitable)
            {
                if (usedInMeal.Contains(r.Id)) continue;
                if (dayUsed.Contains(r.Id) && !favs.Contains(r.Id)) continue;

                var role = DishCompatibility.DetectRole(r.Title);
                if (!anyType && role != wantedRole) continue;
                if (!DishCompatibility.FitsMealStrict(r, meal.MealName, profile.MealsPerDay)) continue;

                bool compatible = true;
                foreach (var other in otherRoles)
                    if (!DishCompatibility.Compatible(role, other)) { compatible = false; break; }
                if (!compatible) continue;

                var testRoles = new List<DishRole>(otherRoles) { role };
                if (!DishCompatibility.HasRequiredGarnish(testRoles, meal.MealName, profile.MealsPerDay))
                    continue;

                double portion = Math.Round(need / Math.Max(1, r.Calories) * 4) / 4.0;
                if (portion < 0.25) portion = 0.25;
                if (portion > 10) portion = 10;

                var cov = PantryCoverageCalculator.ForRecipe(r, portion, pantryDict);
                double urgency = PantryCoverageCalculator.UrgencyBonus(r, profile.Pantry);
                double ts = DishCategories.RecipeScore(r, taste);
                double sim = RecipeSimilarity.SimilarityBonus(r, favSigs);

                double score = Math.Abs(r.Calories * portion - need) * 0.4;
                score -= cov.Percent * 0.5;
                score -= urgency;
                score += ts;
                score -= sim;
                if (favs.Contains(r.Id)) score -= 8;

                int minDays = PantryCoverageCalculator.MinDaysLeft(r, profile.Pantry);

                candidates.Add(new Candidate
                {
                    Recipe = r,
                    Portion = portion,
                    Score = score,
                    Coverage = cov.Percent,
                    DaysToExpiry = minDays
                });
            }

            if (candidates.Count == 0)
            {
                await page.DisplayAlert("Нет вариантов",
                    "Не нашлось подходящих блюд" +
                    (anyType ? "" : " типа «" + DishCompatibility.RoleName(wantedRole) + "»") +
                    ".\n\nПопробуй другой тип или ослабь ограничения в профиле.", "OK");
                return;
            }

            // === ШАГ 3: показываем список ===
            var sorted = candidates.OrderBy(c => c.Score).Take(20).ToList();

            while (true)
            {
                var options = new List<string>();
                foreach (var c in sorted)
                {
                    string mark;
                    if (c.Coverage >= 99) mark = " ✅";
                    else if (c.Coverage >= 80) mark = " 🟢";
                    else if (c.Coverage >= 50) mark = " 🟡";
                    else mark = " 🔴";

                    string expiry = c.DaysToExpiry <= 2 ? " ⏰" : "";

                    string title = c.Recipe.Title;
                    if (title.Length > 32) title = title.Substring(0, 32) + "…";

                    options.Add(title + mark + expiry + "\n   " +
                        (c.Recipe.Calories * c.Portion).ToString("F0") + " ккал · " +
                        c.Portion.ToString("0.##") + " пор · " +
                        c.Coverage.ToString("F0") + "% из дома");
                }
                options.Add("↩️ Другой тип блюда");

                string legend = "✅ всё есть · 🟢 ≥80% · 🟡 ≥50% · 🔴 мало · ⏰ срок истекает";
                string pick = await page.DisplayActionSheet(
                    (anyType ? "Все типы" : DishCompatibility.RoleName(wantedRole)) +
                    " · " + sorted.Count + " вариантов\n" + legend,
                    "Отмена", null, options.ToArray());

                if (pick == null || pick == "Отмена") return;

                if (pick.StartsWith("↩️"))
                {
                    await PickAsync(page, day, mealIndex, dishIndex, profile, planner, storage, onDone);
                    return;
                }

                int idx = options.IndexOf(pick);
                if (idx < 0 || idx >= sorted.Count) continue;

                var chosen = sorted[idx];
                var backup = new MealDish { Recipe = oldDish.Recipe, Portion = oldDish.Portion };

                meal.Dishes[dishIndex] = new MealDish
                {
                    Recipe = chosen.Recipe,
                    Portion = chosen.Portion
                };
                meal.IsFavorite = meal.Dishes.Any(x => x.Recipe != null && favs.Contains(x.Recipe.Id));

                if (onDone != null) onDone();

                bool keep = await page.DisplayAlert("Блюдо заменено",
                    "Было: " + backup.Recipe.Title + "\nСтало: " + chosen.Recipe.Title + "\n\n" +
                    chosen.Coverage.ToString("F0") + "% продуктов из кладовки",
                    "Оставить", "Вернуть прежнее");

                if (!keep)
                {
                    meal.Dishes[dishIndex] = backup;
                    if (onDone != null) onDone();
                }
                return;
            }
        }

        private static string RoleIcon(DishRole role)
        {
            switch (role)
            {
                case DishRole.Soup: return "🍲";
                case DishRole.Main: return "🍛";
                case DishRole.Protein: return "🍖";
                case DishRole.Garnish: return "🥔";
                case DishRole.Salad: return "🥗";
                case DishRole.Porridge: return "🥣";
                case DishRole.Curd: return "🥛";
                case DishRole.Bakery: return "🥞";
                case DishRole.Drink: return "🥤";
                default: return "🍽";
            }
        }
    }
}