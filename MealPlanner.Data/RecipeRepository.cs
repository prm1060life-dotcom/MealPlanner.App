using System.Collections.Generic;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    public static class RecipeRepository
    {
        private static List<Recipe> _cached;
        private static List<Recipe> _custom = new List<Recipe>();
        private static readonly object _lock = new object();

        public static void SetCustomRecipes(List<Recipe> custom)
        {
            lock (_lock)
            {
                _custom = custom ?? new List<Recipe>();
                _cached = null;
            }
        }

        public static List<Recipe> GetAll()
        {
            lock (_lock)
            {
                if (_cached != null) return _cached;

                var baseList = RecipeDatabase.GetAll();
                if (baseList == null || baseList.Count == 0)
                    return baseList ?? new List<Recipe>();

                RecipeQuality.FixAll(baseList);

                var merged = new List<Recipe>(baseList);
                if (_custom.Count > 0)
                {
                    var ids = new HashSet<int>();
                    foreach (var r in merged) ids.Add(r.Id);
                    foreach (var c in _custom)
                        if (c != null && !ids.Contains(c.Id)) merged.Add(c);
                }

                _cached = merged;
                System.Diagnostics.Debug.WriteLine(
                    "RecipeQuality: названий исправлено " + RecipeQuality.TitlesFixed +
                    ", инструкций пересобрано " + RecipeQuality.InstructionsRebuilt +
                    ", своих рецептов " + _custom.Count);
                return merged;
            }
        }
    }
}