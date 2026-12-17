using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public class UserProfile
    {
        public int Age { get; set; }
        public double WeightKg { get; set; }
        public double HeightCm { get; set; }
        public Gender Gender { get; set; }
        public ActivityLevel Activity { get; set; }
        public Goal Goal { get; set; }
        public int MealsPerDay { get; set; } = 3;

        // Исключения по типам рыбы
        public bool ExcludeWhiteFish { get; set; }
        public bool ExcludeRedFish { get; set; }

        // Кэш составленного меню на сегодня
        public string TodayMenuJson { get; set; }
        public DateTime? TodayMenuDate { get; set; }

        public List<AllergyType> Allergies { get; set; } = new List<AllergyType>();
        public DietType Diet { get; set; } = DietType.None;
        public string ExcludedProducts { get; set; } = "";

        public List<FamilyMember> Family { get; set; } = new List<FamilyMember>();
        public BudgetSettings Budget { get; set; } = new BudgetSettings();
        public List<int> FavoriteRecipeIds { get; set; } = new List<int>();
        public List<PantryItem> Pantry { get; set; } = new List<PantryItem>();
        public bool UsePantry { get; set; } = true;
        public List<CookedDish> CookedHistory { get; set; } = new List<CookedDish>();

        public TasteProfile Taste { get; set; } = new TasteProfile();
        public List<LeftoverItem> Leftovers { get; set; } = new List<LeftoverItem>();
        public List<WeekTemplate> WeekTemplates { get; set; } = new List<WeekTemplate>();
        public List<PlannedWeek> PlannedWeeks { get; set; } = new List<PlannedWeek>();

        public Dictionary<int, string> RecipeNotes { get; set; } = new Dictionary<int, string>();
        public List<WeightEntry> WeightLog { get; set; } = new List<WeightEntry>();
        public List<WaterDay> WaterLog { get; set; } = new List<WaterDay>();
        public List<Recipe> CustomRecipes { get; set; } = new List<Recipe>();

        public bool ReminderEnabled { get; set; } = false;
        public int ReminderHour { get; set; } = 20;
        public int ReminderMinute { get; set; } = 0;

        public bool WeekPlanningReminder { get; set; } = true;
        public int WeekPlanningHour { get; set; } = 11;

        public int PeopleCount
        {
            get { return Family != null && Family.Count > 0 ? Family.Count : 1; }
            set { }
        }

        public void EnsureFamily()
        {
            if (Family == null) Family = new List<FamilyMember>();
            if (Taste == null) Taste = new TasteProfile();
            if (Leftovers == null) Leftovers = new List<LeftoverItem>();
            if (WeekTemplates == null) WeekTemplates = new List<WeekTemplate>();
            if (PlannedWeeks == null) PlannedWeeks = new List<PlannedWeek>();
            if (RecipeNotes == null) RecipeNotes = new Dictionary<int, string>();
            if (WeightLog == null) WeightLog = new List<WeightEntry>();
            if (WaterLog == null) WaterLog = new List<WaterDay>();
            if (CustomRecipes == null) CustomRecipes = new List<Recipe>();
            if (Pantry == null) Pantry = new List<PantryItem>();
            if (CookedHistory == null) CookedHistory = new List<CookedDish>();
            if (FavoriteRecipeIds == null) FavoriteRecipeIds = new List<int>();
            if (Allergies == null) Allergies = new List<AllergyType>();

            WeekHelper.Cleanup(PlannedWeeks);

            if (Family.Count == 0 && Age > 0)
            {
                Family.Add(new FamilyMember
                {
                    Name = "Я",
                    IsPrimary = true,
                    IsChild = Age < 18,
                    Age = Age,
                    WeightKg = WeightKg,
                    HeightCm = HeightCm,
                    Gender = Gender,
                    Activity = Activity,
                    Goal = Goal,
                    Allergies = new List<AllergyType>(Allergies),
                    Diet = Diet,
                    ExcludedProducts = ExcludedProducts ?? "",
                    Taste = new TasteProfile()
                });
            }

            var primary = Family.Find(m => m.IsPrimary);
            if (primary != null && Age > 0)
            {
                primary.Age = Age;
                primary.WeightKg = WeightKg;
                primary.HeightCm = HeightCm;
                primary.Gender = Gender;
                primary.Activity = Activity;
                primary.Goal = Goal;
                primary.IsChild = Age < 18;
                primary.Allergies = new List<AllergyType>(Allergies);
                primary.Diet = Diet;
                primary.ExcludedProducts = ExcludedProducts ?? "";
                if (primary.Taste == null) primary.Taste = new TasteProfile();
            }

            foreach (var m in Family)
                if (m.Taste == null) m.Taste = new TasteProfile();
        }

        public void SyncFromPrimary()
        {
            if (Family == null) return;
            var p = Family.Find(m => m.IsPrimary);
            if (p == null) return;
            Age = p.Age;
            WeightKg = p.WeightKg;
            HeightCm = p.HeightCm;
            Gender = p.Gender;
            Activity = p.Activity;
            Goal = p.Goal;
            Allergies = p.Allergies != null ? new List<AllergyType>(p.Allergies) : new List<AllergyType>();
            Diet = p.Diet;
            ExcludedProducts = p.ExcludedProducts ?? "";
        }

        public string GetNote(int recipeId)
        {
            if (RecipeNotes == null) return "";
            string s;
            return RecipeNotes.TryGetValue(recipeId, out s) ? s : "";
        }

        public void SetNote(int recipeId, string note)
        {
            if (RecipeNotes == null) RecipeNotes = new Dictionary<int, string>();
            if (string.IsNullOrWhiteSpace(note))
            {
                if (RecipeNotes.ContainsKey(recipeId)) RecipeNotes.Remove(recipeId);
            }
            else RecipeNotes[recipeId] = note.Trim();
        }

        public bool IsFavorite(int recipeId)
        {
            return FavoriteRecipeIds != null && FavoriteRecipeIds.Contains(recipeId);
        }

        public void ToggleFavorite(int recipeId)
        {
            if (FavoriteRecipeIds == null) FavoriteRecipeIds = new List<int>();
            if (FavoriteRecipeIds.Contains(recipeId)) FavoriteRecipeIds.Remove(recipeId);
            else FavoriteRecipeIds.Add(recipeId);
        }

        public string ReminderTimeText
        {
            get { return ReminderHour.ToString("00") + ":" + ReminderMinute.ToString("00"); }
        }

        public string PeopleText
        {
            get
            {
                int n = PeopleCount;
                int children = FamilyHelper.ChildCount(Family);
                string baseText = n == 1 ? "Только я" : n + " чел.";
                if (children > 0) baseText += " (детей: " + children + ")";
                return baseText;
            }
        }
    }
}