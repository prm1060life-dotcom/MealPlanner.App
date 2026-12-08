using System.Collections.Generic;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    public static class RecipeRepository
    {
        public static List<Recipe> GetAll()
        {
            return RecipeDatabase.GetAll();
        }
    }
}