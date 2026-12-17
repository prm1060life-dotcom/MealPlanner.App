using System.Collections.Generic;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    public static class RecipeRepository
    {
        private static List<Recipe> _cached;
        private static readonly object _lock = new object();

        public static List<Recipe> GetAll()
        {
            lock (_lock)
            {
                if (_cached != null) return _cached;

                var list = RecipeDatabase.GetAll();
                if (list != null && list.Count > 0)
                {
                    RecipeQuality.FixAll(list);
                    _cached = list;
                    System.Diagnostics.Debug.WriteLine(
                        "RecipeQuality: названий исправлено " + RecipeQuality.TitlesFixed +
                        ", инструкций пересобрано " + RecipeQuality.InstructionsRebuilt);
                }
                return list;
            }
        }
    }
}