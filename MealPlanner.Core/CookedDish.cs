using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public class CookedDish
    {
        public int RecipeId { get; set; }
        public string Title { get; set; }
        public DateTime CookedAt { get; set; } = DateTime.Now;
        public double Portions { get; set; } = 1.0;

        public double Calories { get; set; }
        public double Proteins { get; set; }
        public double Fats { get; set; }
        public double Carbs { get; set; }

        public List<UsedIngredient> Used { get; set; } = new List<UsedIngredient>();

        public string PortionsText
        {
            get { return Portions.ToString("0.##") + " пор."; }
        }

        public string TimeText
        {
            get { return CookedAt.ToString("HH:mm"); }
        }
    }

    public class UsedIngredient
    {
        public string Name { get; set; }
        public string Canonical { get; set; }
        public double Grams { get; set; }
        public bool WasEnough { get; set; } = true;

        public string Text
        {
            get
            {
                string v = Grams >= 1000 ? (Grams / 1000.0).ToString("0.##") + " кг" : Grams.ToString("F0") + " г";
                return Name + " — " + v + (WasEnough ? "" : " (не хватило)");
            }
        }
    }

    public static class CookingHelper
    {
        public static CookedDish Cook(Recipe recipe, double portions, List<PantryItem> pantry)
        {
            var record = new CookedDish
            {
                RecipeId = recipe.Id,
                Title = recipe.Title,
                Portions = portions,
                CookedAt = DateTime.Now,
                Calories = recipe.Calories * portions,
                Proteins = recipe.Proteins * portions,
                Fats = recipe.Fats * portions,
                Carbs = recipe.Carbs * portions
            };

            if (recipe.Ingredients == null) return record;

            foreach (var ing in recipe.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;

                string canon = IngredientNormalizer.Normalize(ing.ProductName);
                double need = ing.AmountGrams * portions;
                double taken = 0;
                double remaining = need;

                if (pantry != null)
                {
                    foreach (var p in pantry)
                    {
                        if (p.Canonical != canon || p.AmountGrams <= 0) continue;
                        double take = Math.Min(p.AmountGrams, remaining);
                        p.AmountGrams -= take;
                        remaining -= take;
                        taken += take;
                        if (remaining <= 0.01) break;
                    }
                }

                record.Used.Add(new UsedIngredient
                {
                    Name = IngredientNormalizer.DisplayName(ing.ProductName),
                    Canonical = canon,
                    Grams = taken > 0 ? taken : need,
                    WasEnough = pantry != null && remaining <= 0.01
                });
            }

            if (pantry != null)
                pantry.RemoveAll(p => p.AmountGrams <= 0.5);

            return record;
        }

        public static void Undo(CookedDish record, List<PantryItem> pantry)
        {
            if (record == null || record.Used == null || pantry == null) return;
            foreach (var u in record.Used)
            {
                if (!u.WasEnough) continue;
                var existing = pantry.Find(p => p.Canonical == u.Canonical);
                if (existing != null) existing.AmountGrams += u.Grams;
                else pantry.Add(new PantryItem
                {
                    Name = u.Name.ToLower(),
                    Canonical = u.Canonical,
                    AmountGrams = u.Grams
                });
            }
        }

        public static MacroTargets EatenOn(List<CookedDish> history, DateTime date)
        {
            var t = new MacroTargets();
            if (history == null) return t;
            foreach (var c in history)
            {
                if (c.CookedAt.Date != date.Date) continue;
                t.Calories += c.Calories;
                t.Proteins += c.Proteins;
                t.Fats += c.Fats;
                t.Carbs += c.Carbs;
            }
            return t;
        }

        public static CookedDish Find(List<CookedDish> history, int recipeId, DateTime date)
        {
            if (history == null) return null;
            foreach (var c in history)
                if (c.RecipeId == recipeId && c.CookedAt.Date == date.Date) return c;
            return null;
        }
    }
}