using System;
using System.Collections.Generic;
using System.Linq;
using MealPlanner.Core;

namespace MealPlanner.Services
{
    public class MenuPlanner
    {
        // === ОГРАНИЧЕНИЯ ПОИСКА (защита от комбинаторного взрыва) ===
        private const int MaxDishes = 3;          // макс блюд в приёме (было 4)
        private const int Prefilter = 10;         // рецептов-кандидатов (было 18)
        private const int MaxCandidates = 3000;   // потолок найденных комбинаций
        private const int MaxEnumerateSteps = 60000; // потолок шагов перебора

        private const double FavoriteBonus = 8;
        private const double PantryBonus = 14;

        private int _steps;   // счётчик шагов внутри одного BuildCombo

        public double MinPantryCoverage { get; set; } = 80.0;
        public bool UsePantry { get; set; } = true;
        public bool PrioritizeLeftovers { get; set; } = true;

        public bool IsSuitable(Recipe recipe, UserProfile profile)
        {
            if (recipe == null || recipe.Calories <= 0) return false;

            // Соусы, заготовки, варенье — не блюда для меню
            string t = recipe.Title.ToLower();
            if (t.StartsWith("соус ") || t.StartsWith("варенье") ||
                t.StartsWith("джем") || t.StartsWith("повидло") ||
                t.StartsWith("конфитюр") || t.StartsWith("заморозка") ||
                t.Contains("на зиму") || t.Contains("сушёные") ||
                t.Contains("маринованн") || t.Contains("квашеная") ||
                t.Contains("солёные в банке"))
                return false;

            if (!FishHelper.RecipeAllowed(recipe, profile.ExcludeWhiteFish, profile.ExcludeRedFish))
                return false;

            profile.EnsureFamily();
            var taste = FamilyHelper.MergeTastes(profile.Family, profile.Taste);

            if (taste != null && taste.IsDisliked(recipe.Id)) return false;
            if (taste != null && taste.GetRecipeFrequency(recipe.Id) == FrequencyPreference.Never) return false;

            var allAllergies = FamilyHelper.UnionAllergies(profile.Family);
            if (allAllergies.Count == 0 && profile.Allergies != null)
                allAllergies = profile.Allergies;

            if (recipe.ContainsAllergens != null)
                foreach (var a in allAllergies)
                    if (recipe.ContainsAllergens.Contains(a)) return false;

            var diet = FamilyHelper.StrictestDiet(profile.Family);
            if (diet == DietType.None) diet = profile.Diet;

            if (diet == DietType.Soviet)
            {
                bool isSoviet = recipe.SuitableDiets != null &&
                                recipe.SuitableDiets.Contains(DietType.Soviet);
                if (!isSoviet) return false;
            }
            else if (diet != DietType.None &&
                     (recipe.SuitableDiets == null || !recipe.SuitableDiets.Contains(diet)))
                return false;

            string excluded = FamilyHelper.UnionExcluded(profile.Family);
            if (string.IsNullOrWhiteSpace(excluded)) excluded = profile.ExcludedProducts;

            if (!string.IsNullOrWhiteSpace(excluded) && recipe.Ingredients != null)
            {
                var words = excluded.ToLower().Split(',');
                foreach (var ing in recipe.Ingredients)
                {
                    if (ing == null || string.IsNullOrEmpty(ing.ProductName)) continue;
                    string n = ing.ProductName.ToLower();
                    foreach (var ex in words)
                    {
                        string w = ex.Trim();
                        if (w.Length > 0 && n.Contains(w)) return false;
                    }
                }
            }
            return true;
        }

        private class Option
        {
            public Recipe Recipe;
            public double Portion;
            public double Calories;
            public DishRole Role;
            public double PantryScore;
            public double ExpiryScore;
            public double TasteScore;
            public double SimilarityScore;
            public double CoveragePercent;
        }

        // Только 3 варианта порции вместо 9 — главный источник экономии
        private static List<double> PortionsFor(double target, double recipeKcal)
        {
            if (recipeKcal <= 0) return new List<double> { 1.0 };
            double ideal = target / recipeKcal;
            double baseP = Math.Round(ideal * 4.0) / 4.0;

            var list = new List<double>();
            for (double delta = -0.25; delta <= 0.251; delta += 0.25)
            {
                double v = Math.Round(baseP + delta, 2);
                if (v >= 0.25 && v <= 10.0 && !list.Contains(v)) list.Add(v);
            }
            if (list.Count == 0) list.Add(Math.Max(0.25, Math.Round(ideal, 2)));
            return list;
        }

        private double PantryCoverage(Recipe r, Dictionary<string, double> pantry)
        {
            if (r.Ingredients == null || r.Ingredients.Count == 0) return 0;
            int have = 0, total = 0;
            foreach (var ing in r.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                total++;
                string canon = IngredientNormalizer.Normalize(ing.ProductName);
                double amount;
                if (pantry.TryGetValue(canon, out amount) && amount > 0) have++;
            }
            return total > 0 ? (double)have / total : 0;
        }

        private List<MealDish> BuildCombo(double targetMin, double targetIdeal, double targetMax,
            List<Recipe> pool, HashSet<int> dayUsed, HashSet<int> favorites,
            Dictionary<string, double> pantry, string mealName, int seed,
            List<PantryItem> pantryItems, TasteProfile taste, int mealsPerDay, List<Recipe> allRecipes)
        {
            var rnd = new Random(seed);
            bool usePantry = UsePantry && pantry != null && pantry.Count > 0;

            var fitting = pool
                .Where(r => !DishCompatibility.IsDrink(r.Title))
                .Where(r => DishCompatibility.FitsMealStrict(r, mealName, mealsPerDay))
                .ToList();

            if (fitting.Count == 0) fitting = pool;

            // Префильтр: НЕ удваиваем при кладовке — это и вызывало взрыв
            List<Recipe> ranked;
            if (usePantry)
            {
                ranked = fitting
                    .Select(r => new
                    {
                        R = r,
                        Cov = PantryCoverageCalculator.ForRecipe(r, 1.0, pantry).Percent,
                        Urg = PantryCoverageCalculator.UrgencyBonus(r, pantryItems)
                    })
                    .OrderByDescending(x => x.Cov * 2 + x.Urg)
                    .ThenBy(x => Math.Abs(x.R.Calories - targetIdeal * 0.5))
                    .Take(Prefilter)
                    .Select(x => x.R)
                    .ToList();
            }
            else
            {
                ranked = fitting.OrderBy(r => Math.Abs(r.Calories - targetIdeal * 0.5))
                    .Take(Prefilter).ToList();
            }

            if (ranked.Count == 0) return new List<MealDish>();

            var oftenIds = new HashSet<int>();
            if (taste != null && taste.RecipeFrequency != null)
                foreach (var kv in taste.RecipeFrequency)
                    if (kv.Value == FrequencyPreference.Often) oftenIds.Add(kv.Key);

            var favSignatures = RecipeSimilarity.BuildFavoriteSignatures(
                favorites != null ? new List<int>(favorites) : null, allRecipes);

            bool isEvening = mealName != null && mealName.ToLower().Contains("ужин");

            var options = new List<Option>();
            foreach (var r in ranked)
            {
                var role = DishCompatibility.DetectRole(r.Title);
                double ps = usePantry ? PantryCoverage(r, pantry) : 0;
                double exp = PantryCoverageCalculator.UrgencyBonus(r, pantryItems);
                double ts = DishCategories.RecipeScore(r, taste);
                double sim = RecipeSimilarity.SimilarityBonus(r, favSignatures);
                double eveningFactor = isEvening
                    ? DishCompatibility.EveningPortionFactor(r.Title, mealName, mealsPerDay) : 1.0;

                foreach (var portion in PortionsFor(targetIdeal, r.Calories))
                {
                    double finalPortion = portion;
                    if (eveningFactor < 1.0)
                    {
                        finalPortion = Math.Round(portion * eveningFactor * 4) / 4.0;
                        if (finalPortion < 0.25) finalPortion = 0.25;
                    }

                    double covPercent = usePantry
                        ? PantryCoverageCalculator.ForRecipe(r, finalPortion, pantry).Percent : 0;

                    options.Add(new Option
                    {
                        Recipe = r,
                        Portion = finalPortion,
                        Calories = r.Calories * finalPortion,
                        Role = role,
                        PantryScore = ps,
                        ExpiryScore = exp,
                        TasteScore = ts,
                        SimilarityScore = sim,
                        CoveragePercent = covPercent
                    });
                }
            }

            var candidates = new List<KeyValuePair<double, List<Option>>>();
            _steps = 0;

            for (int n = 1; n <= MaxDishes; n++)
            {
                Enumerate(options, n, 0, new List<Option>(), dayUsed, favorites,
                    targetMin, targetIdeal, targetMax, candidates, mealName, mealsPerDay, oftenIds);
                if (_steps >= MaxEnumerateSteps) break;
            }

            // Фильтр по покрытию кладовкой
            if (usePantry && candidates.Count > 0)
            {
                var filtered = new List<KeyValuePair<double, List<Option>>>();
                foreach (var c in candidates)
                {
                    double totalG = 0, fromP = 0;
                    foreach (var o in c.Value)
                    {
                        var cv = PantryCoverageCalculator.ForRecipe(o.Recipe, o.Portion, pantry);
                        totalG += cv.TotalGrams;
                        fromP += cv.FromPantryGrams;
                    }
                    double pct = totalG > 0 ? fromP / totalG * 100 : 0;
                    if (pct >= MinPantryCoverage - 0.5) filtered.Add(c);
                }

                if (filtered.Count > 0) candidates = filtered;
                else
                {
                    candidates = candidates
                        .OrderByDescending(c =>
                        {
                            double tg = 0, fp = 0;
                            foreach (var o in c.Value)
                            {
                                var cv = PantryCoverageCalculator.ForRecipe(o.Recipe, o.Portion, pantry);
                                tg += cv.TotalGrams; fp += cv.FromPantryGrams;
                            }
                            return tg > 0 ? fp / tg : 0;
                        })
                        .Take(5).ToList();
                }
            }

            if (candidates.Count == 0)
            {
                var safeSingle = ranked
                    .Where(r => !dayUsed.Contains(r.Id))
                    .Where(r => DishCompatibility.DetectRole(r.Title) != DishRole.Protein)
                    .OrderBy(r => Math.Abs(r.Calories - targetIdeal))
                    .FirstOrDefault();

                if (safeSingle != null)
                {
                    double pp = Math.Round(targetIdeal / safeSingle.Calories * 4) / 4.0;
                    if (pp < 0.25) pp = 0.25;
                    if (pp > 10) pp = 10;
                    return new List<MealDish> { new MealDish { Recipe = safeSingle, Portion = pp } };
                }

                var protein = ranked.FirstOrDefault(r =>
                    DishCompatibility.DetectRole(r.Title) == DishRole.Protein && !dayUsed.Contains(r.Id));
                var garnish = ranked.FirstOrDefault(r =>
                    DishCompatibility.DetectRole(r.Title) == DishRole.Garnish && !dayUsed.Contains(r.Id));

                if (protein != null && garnish != null)
                {
                    double half = targetIdeal / 2;
                    double p1 = Math.Round(half / protein.Calories * 4) / 4.0;
                    double p2 = Math.Round(half / garnish.Calories * 4) / 4.0;
                    if (p1 < 0.25) p1 = 0.25;
                    if (p2 < 0.25) p2 = 0.25;
                    return new List<MealDish>
                    {
                        new MealDish { Recipe = protein, Portion = p1 },
                        new MealDish { Recipe = garnish, Portion = p2 }
                    };
                }

                var last = ranked.FirstOrDefault(r =>
                    DishCompatibility.DetectRole(r.Title) != DishRole.Protein) ?? ranked.First();
                double lp = Math.Round(targetIdeal / last.Calories * 4) / 4.0;
                if (lp < 0.25) lp = 0.25;
                return new List<MealDish> { new MealDish { Recipe = last, Portion = lp } };
            }

            candidates.Sort((a, b) => a.Key.CompareTo(b.Key));
            double best = candidates[0].Key;
            var near = candidates.Where(c => c.Key <= best + 15).Take(8).ToList();
            var pick = near[rnd.Next(near.Count)].Value;

            var result = new List<MealDish>();
            foreach (var o in pick)
                result.Add(new MealDish { Recipe = o.Recipe, Portion = o.Portion });
            return result;
        }

        private void Enumerate(List<Option> options, int need, int start, List<Option> current,
            HashSet<int> dayUsed, HashSet<int> favorites,
            double targetMin, double targetIdeal, double targetMax,
            List<KeyValuePair<double, List<Option>>> results,
            string mealName, int mealsPerDay, HashSet<int> oftenIds)
        {
            // ЖЁСТКИЕ ПОТОЛКИ — гарантируют завершение
            if (_steps >= MaxEnumerateSteps) return;
            if (results.Count >= MaxCandidates) return;
            _steps++;

            if (current.Count == need)
            {
                var ids = new HashSet<int>();
                var roles = new List<DishRole>();
                int nonStandard = 0;
                double total = 0, penalty = 0, bonus = 0;

                foreach (var o in current)
                {
                    if (!ids.Add(o.Recipe.Id)) return;

                    bool allowRepeat = (oftenIds != null && oftenIds.Contains(o.Recipe.Id)) ||
                                       (favorites != null && favorites.Contains(o.Recipe.Id));
                    if (dayUsed.Contains(o.Recipe.Id) && !allowRepeat) return;

                    if (Math.Abs(o.Portion - 1.0) > 0.01) nonStandard++;

                    total += o.Calories;
                    roles.Add(o.Role);

                    if (favorites != null && favorites.Contains(o.Recipe.Id)) bonus += FavoriteBonus;
                    bonus += o.PantryScore * PantryBonus * 2;
                    bonus += o.ExpiryScore;
                    bonus += o.CoveragePercent * 0.8;

                    penalty += o.TasteScore;
                    penalty += o.SimilarityScore;
                    penalty += DishCompatibility.EveningPenalty(o.Recipe.Title, mealName, mealsPerDay);
                    penalty += DishCompatibility.BreakfastBonus(o.Recipe.Title, mealName, mealsPerDay);
                }

                if (total < targetMin * 0.85) return;
                if (total > targetMax * 1.15) return;
                if (nonStandard > 2) return;
                if (!DishCompatibility.AllCompatible(roles)) return;
                if (!DishCompatibility.HasRequiredGarnish(roles, mealName, mealsPerDay)) return;

                penalty += nonStandard * 3;
                double deviation = Math.Abs(total - targetIdeal) * 0.5;
                double score = deviation + penalty - bonus;

                results.Add(new KeyValuePair<double, List<Option>>(score, new List<Option>(current)));
                return;
            }

            for (int i = start; i < options.Count; i++)
            {
                if (_steps >= MaxEnumerateSteps) return;
                if (results.Count >= MaxCandidates) return;

                current.Add(options[i]);
                Enumerate(options, need, i + 1, current, dayUsed, favorites,
                    targetMin, targetIdeal, targetMax, results, mealName, mealsPerDay, oftenIds);
                current.RemoveAt(current.Count - 1);
            }
        }

        private HashSet<int> FavSet(UserProfile p)
        {
            return p.FavoriteRecipeIds != null ? new HashSet<int>(p.FavoriteRecipeIds) : new HashSet<int>();
        }

        private Dictionary<string, double> PantryDict(UserProfile p)
        {
            return p.UsePantry ? PantryHelper.ToDict(p.Pantry) : new Dictionary<string, double>();
        }

        public DayPlan BuildDay(DateTime date, UserProfile profile, List<Recipe> allRecipes)
        {
            var day = new DayPlan { Date = date };
            FillDay(day, profile, allRecipes, null);
            return day;
        }

        private void FillDay(DayPlan day, UserProfile profile, List<Recipe> allRecipes, DayPlan existing)
        {
            var suitable = allRecipes.Where(r => IsSuitable(r, profile)).ToList();
            if (suitable.Count == 0) { day.Meals = new List<PlannedMeal>(); return; }

            var favs = FavSet(profile);
            var pantry = PantryDict(profile);
            var taste = FamilyHelper.MergeTastes(profile.Family, profile.Taste);
            var daily = MacroCalculator.CalculateDaily(profile);

            int n = profile.MealsPerDay;
            string[] names = CalorieCalculator.GetMealNames(n);
            double[] ideal = CalorieCalculator.DistributeByMeals(daily.Calories, n);
            double[] mins = CalorieCalculator.MinPerMeal(daily.Calories, n);
            double[] maxs = CalorieCalculator.MaxPerMeal(daily.Calories, n);

            var usedIds = new HashSet<int>();
            var result = new List<PlannedMeal>();
            int seedBase = day.Date.DayOfYear * 100;
            double accumulated = 0;

            for (int i = 0; i < n; i++)
            {
                if (existing != null && i < existing.Meals.Count &&
                    existing.Meals[i].IsFavorite && existing.Meals[i].Dishes.Count > 0)
                {
                    var keep = existing.Meals[i];
                    result.Add(keep);
                    accumulated += keep.Calories;
                    foreach (var d in keep.Dishes) if (d.Recipe != null) usedIds.Add(d.Recipe.Id);
                    continue;
                }

                double left = daily.Calories - accumulated;
                if (left < 150) left = 150;
                int remainingMeals = n - i;

                double targetIdeal = ideal[i];
                double targetMin = mins[i];
                double targetMax = maxs[i];

                if (remainingMeals == 1)
                {
                    targetIdeal = left;
                    targetMin = left * 0.85;
                    targetMax = left * 1.15;
                }
                else
                {
                    double share = ideal[i];
                    double restSum = 0;
                    for (int j = i; j < n; j++) restSum += ideal[j];
                    if (restSum > 0) targetIdeal = left * (share / restSum);
                    targetMin = Math.Min(targetMin, targetIdeal * 0.7);
                    targetMax = Math.Max(targetMax, targetIdeal * 1.3);
                    if (targetMax > left) targetMax = left;
                }

                var dishes = BuildCombo(targetMin, targetIdeal, targetMax, suitable, usedIds,
                    favs, pantry, names[i], seedBase + i, profile.Pantry, taste, n, allRecipes);

                bool hasFav = false;
                double mealKcal = 0;
                foreach (var d in dishes)
                {
                    if (d.Recipe == null) continue;
                    usedIds.Add(d.Recipe.Id);
                    mealKcal += d.Calories;
                    if (favs.Contains(d.Recipe.Id)) hasFav = true;
                }
                accumulated += mealKcal;

                var drink = PickDrink(suitable, usedIds, names[i], seedBase + i,
                    profile.PeopleCount, dishes);
                if (drink != null)
                {
                    dishes.Add(drink);
                    usedIds.Add(drink.Recipe.Id);
                    mealKcal += drink.Calories;
                }

                result.Add(new PlannedMeal
                {
                    MealName = names[i],
                    Dishes = dishes,
                    TargetCalories = Math.Round(targetIdeal),
                    IsFavorite = hasFav
                });
            }
            day.Meals = result;
        }

        public bool ReplaceDish(DayPlan day, int mealIndex, int dishIndex,
            UserProfile profile, List<Recipe> recipes)
        {
            if (day == null || day.Meals == null) return false;
            if (mealIndex < 0 || mealIndex >= day.Meals.Count) return false;

            var meal = day.Meals[mealIndex];
            if (dishIndex < 0 || dishIndex >= meal.Dishes.Count) return false;

            var suitable = recipes.Where(r => IsSuitable(r, profile)).ToList();
            if (suitable.Count == 0) return false;

            double otherCalories = 0;
            var usedInMeal = new HashSet<int>();
            var otherRoles = new List<DishRole>();

            for (int i = 0; i < meal.Dishes.Count; i++)
            {
                var d = meal.Dishes[i];
                if (d.Recipe != null)
                {
                    usedInMeal.Add(d.Recipe.Id);
                    if (i != dishIndex)
                    {
                        otherCalories += d.Calories;
                        otherRoles.Add(DishCompatibility.DetectRole(d.Recipe.Title));
                    }
                }
            }

            var dayUsed = new HashSet<int>();
            for (int m = 0; m < day.Meals.Count; m++)
            {
                if (m == mealIndex) continue;
                foreach (var d in day.Meals[m].Dishes)
                    if (d.Recipe != null) dayUsed.Add(d.Recipe.Id);
            }

            double need = meal.TargetCalories - otherCalories;
            if (need < 50) need = 50;

            var favs = FavSet(profile);
            var pantry = PantryDict(profile);
            var taste = FamilyHelper.MergeTastes(profile.Family, profile.Taste);
            var favSigs = RecipeSimilarity.BuildFavoriteSignatures(profile.FavoriteRecipeIds, recipes);

            var cands = new List<KeyValuePair<double, MealDish>>();

            foreach (var r in suitable)
            {
                if (usedInMeal.Contains(r.Id)) continue;
                if (dayUsed.Contains(r.Id) && !favs.Contains(r.Id)) continue;

                var role = DishCompatibility.DetectRole(r.Title);
                if (!DishCompatibility.FitsMealStrict(r, meal.MealName, profile.MealsPerDay)) continue;

                bool ok = true;
                foreach (var other in otherRoles)
                    if (!DishCompatibility.Compatible(role, other)) { ok = false; break; }
                if (!ok) continue;

                var testRoles = new List<DishRole>(otherRoles) { role };
                if (!DishCompatibility.HasRequiredGarnish(testRoles, meal.MealName, profile.MealsPerDay))
                    continue;

                double ps = PantryCoverage(r, pantry);
                double exp = PantryHelper.ExpiryBonus(profile.Pantry, r);
                double ts = DishCategories.RecipeScore(r, taste);
                double sim = RecipeSimilarity.SimilarityBonus(r, favSigs);
                double ef = DishCompatibility.EveningPortionFactor(r.Title, meal.MealName, profile.MealsPerDay);

                foreach (var portion in PortionsFor(need, r.Calories))
                {
                    double fp = portion;
                    if (ef < 1.0)
                    {
                        fp = Math.Round(portion * ef * 4) / 4.0;
                        if (fp < 0.25) fp = 0.25;
                    }
                    double kcal = r.Calories * fp;

                    double score = Math.Abs(kcal - need) * 0.6;
                    if (favs.Contains(r.Id)) score -= FavoriteBonus;
                    score -= ps * PantryBonus;
                    score -= exp;
                    score += ts;
                    score += sim;
                    score += DishCompatibility.EveningPenalty(r.Title, meal.MealName, profile.MealsPerDay);

                    cands.Add(new KeyValuePair<double, MealDish>(score,
                        new MealDish { Recipe = r, Portion = fp }));
                }
            }

            if (cands.Count == 0) return false;

            cands.Sort((a, b) => a.Key.CompareTo(b.Key));
            double best = cands[0].Key;
            var near = cands.Where(c => c.Key <= best + 12).Take(6).ToList();

            meal.Dishes[dishIndex] = near[new Random().Next(near.Count)].Value;
            meal.IsFavorite = meal.Dishes.Any(d => d.Recipe != null && favs.Contains(d.Recipe.Id));
            return true;
        }

        public void RebuildMeal(DayPlan day, int mealIndex, UserProfile profile, List<Recipe> recipes)
        {
            if (day == null || mealIndex < 0 || mealIndex >= day.Meals.Count) return;

            var suitable = recipes.Where(r => IsSuitable(r, profile)).ToList();
            if (suitable.Count == 0) return;

            var otherIds = new HashSet<int>();
            double otherKcal = 0;
            for (int i = 0; i < day.Meals.Count; i++)
            {
                if (i == mealIndex) continue;
                foreach (var d in day.Meals[i].Dishes)
                    if (d.Recipe != null) { otherIds.Add(d.Recipe.Id); otherKcal += d.Calories; }
            }

            var daily = MacroCalculator.CalculateDaily(profile);
            double left = daily.Calories - otherKcal;
            if (left < 150) left = 150;

            var dishes = BuildCombo(left * 0.8, left, left * 1.2, suitable, otherIds,
                FavSet(profile), PantryDict(profile), day.Meals[mealIndex].MealName,
                new Random().Next(100000), profile.Pantry,
                FamilyHelper.MergeTastes(profile.Family, profile.Taste),
                profile.MealsPerDay, recipes);

            var favs = FavSet(profile);
            day.Meals[mealIndex].Dishes = dishes;
            day.Meals[mealIndex].TargetCalories = Math.Round(left);
            day.Meals[mealIndex].IsFavorite = dishes.Any(d => d.Recipe != null && favs.Contains(d.Recipe.Id));
        }

        public void RebuildDay(DayPlan day, UserProfile profile, List<Recipe> recipes)
        {
            FillDay(day, profile, recipes, day);
        }

        public void RebuildRange(List<DayPlan> plan, int startIndex, int count,
            UserProfile profile, List<Recipe> recipes)
        {
            if (plan == null) return;
            int end = Math.Min(startIndex + count, plan.Count);
            for (int i = Math.Max(0, startIndex); i < end; i++)
                FillDay(plan[i], profile, recipes, plan[i]);
        }

        public List<DayPlan> BuildPlan(UserProfile profile, BudgetSettings budget, List<Recipe> recipes)
        {
            int days;
            switch (budget.Period)
            {
                case PlanPeriod.Day: days = 1; break;
                case PlanPeriod.Week: days = 7; break;
                case PlanPeriod.Month: days = 30; break;
                default: days = 7; break;
            }
            var plan = new List<DayPlan>();
            for (int d = 0; d < days; d++)
                plan.Add(BuildDay(DateTime.Today.AddDays(d), profile, recipes));
            return plan;
        }

        public List<DayPlan> BuildPlanFrom(UserProfile profile, DateTime startDate, int days, List<Recipe> recipes)
        {
            var plan = new List<DayPlan>();
            for (int d = 0; d < days; d++)
                plan.Add(BuildDay(startDate.AddDays(d), profile, recipes));
            return plan;
        }

        private MealDish PickDrink(List<Recipe> pool, HashSet<int> used, string mealName,
            int seed, int peopleCount, List<MealDish> foodDishes)
        {
            if (foodDishes == null || foodDishes.Count == 0) return null;

            bool hasRealFood = false;
            foreach (var d in foodDishes)
            {
                if (d.Recipe == null) continue;
                if (!DishCompatibility.IsDrink(d.Recipe.Title)) { hasRealFood = true; break; }
            }
            if (!hasRealFood) return null;

            var drinks = pool.Where(r => DishCompatibility.IsDrink(r.Title) && !used.Contains(r.Id)).ToList();
            if (drinks.Count == 0) return null;

            var rnd = new Random(seed + 777);
            string m = (mealName ?? "").ToLower();

            List<Recipe> preferred;
            if (m.Contains("завтрак"))
                preferred = drinks.Where(r => ContainsAny(r.Title, "какао", "кофе", "чай", "молоко", "смузи")).ToList();
            else if (m.Contains("полдник") || m.Contains("перекус"))
                preferred = drinks.Where(r => ContainsAny(r.Title, "кефир", "йогурт", "сок", "смузи", "кисель")).ToList();
            else
                preferred = drinks.Where(r => ContainsAny(r.Title, "компот", "морс", "квас", "чай", "вода", "узвар")).ToList();

            if (preferred.Count == 0) preferred = drinks;
            var pick = preferred[rnd.Next(preferred.Count)];

            double portion = Math.Max(1, peopleCount);
            if (portion > 6) portion = 6;
            return new MealDish { Recipe = pick, Portion = portion };
        }

        private static bool ContainsAny(string text, params string[] words)
        {
            if (string.IsNullOrEmpty(text)) return false;
            string t = text.ToLower();
            foreach (var w in words) if (t.Contains(w)) return true;
            return false;
        }
    }
}