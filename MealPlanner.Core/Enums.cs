namespace MealPlanner.Core
{
    public enum Gender { Male, Female }
    public enum ActivityLevel { Sedentary, Light, Moderate, Active, VeryActive }
    public enum Goal { LoseWeight, Maintain, GainWeight }

    public enum AllergyType
    {
        Milk = 0, Gluten = 1, Nuts = 2, Eggs = 3, Fish = 4, Seafood = 5,
        Soy = 6, Honey = 7, Citrus = 8, Peanuts = 9, Sesame = 10, Celery = 11,
        Mustard = 12, Lupin = 13, Sulfites = 14, Chocolate = 15, Strawberry = 16,
        Tomato = 17, Corn = 18, Mushrooms = 19, Garlic = 20, RedMeat = 21,
        Cephalopod = 22
    }

    // Тип меню / кухня
    public enum DietType
    {
        None = 0,
        Vegetarian = 1,
        Vegan = 2,
        LowCarb = 3,
        HighProtein = 4,
        Halal = 5,
        LactoseFree = 6,
        Soviet = 7          // НОВОЕ: кухня СССР по сборнику рецептур
    }

    public enum PlanPeriod { Day, Week, Month }

    public enum FrequencyPreference { Normal = 0, Often = 1, Rarely = 2, Never = 3 }

    public enum DishCategory
    {
        Soups, Porridge, Meat, Fish, Pasta, Salads, Curd, Vegetables, Bakery, Eggs, Other
    }
}