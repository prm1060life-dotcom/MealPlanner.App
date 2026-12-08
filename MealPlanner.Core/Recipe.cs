using System.Collections.Generic;

namespace MealPlanner.Core
{
    public class Ingredient
    {
        public string ProductName { get; set; }
        public double AmountGrams { get; set; }
        public bool IsOptional { get; set; }
    }

    public class Recipe
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Instructions { get; set; }
        public int Portions { get; set; } = 1;
        public int CookTimeMinutes { get; set; }
        public double Calories { get; set; }
        public double Proteins { get; set; }
        public double Fats { get; set; }
        public double Carbs { get; set; }

        // Фото готового блюда (URL с 1000.menu)
        public string ImageUrl { get; set; } = "";

        public List<Ingredient> Ingredients { get; set; } = new List<Ingredient>();
        public List<DietType> SuitableDiets { get; set; } = new List<DietType>();
        public List<AllergyType> ContainsAllergens { get; set; } = new List<AllergyType>();
    }
}