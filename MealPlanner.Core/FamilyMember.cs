using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public class FamilyMember
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N").Substring(0, 8);
        public string Name { get; set; } = "";
        public bool IsChild { get; set; }
        public int Age { get; set; }
        public double WeightKg { get; set; }
        public double HeightCm { get; set; }
        public Gender Gender { get; set; }
        public ActivityLevel Activity { get; set; } = ActivityLevel.Moderate;
        public Goal Goal { get; set; } = Goal.Maintain;

        // Исключения по типам рыбы
        public bool ExcludeWhiteFish { get; set; }
        public bool ExcludeRedFish { get; set; }

        // Кэш составленного меню на сегодня
        public string TodayMenuJson { get; set; }
        public DateTime? TodayMenuDate { get; set; }

        public List<AllergyType> Allergies { get; set; } = new List<AllergyType>();
        public DietType Diet { get; set; } = DietType.None;
        public string ExcludedProducts { get; set; } = "";

        // Индивидуальные вкусы члена семьи
        public TasteProfile Taste { get; set; } = new TasteProfile();

        public bool IsPrimary { get; set; }

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(Name)) return Name;
                return IsPrimary ? "Я" : (IsChild ? "Ребёнок" : "Взрослый");
            }
        }

        public string Summary
        {
            get
            {
                string who = IsChild ? "👶" : (Gender == Gender.Male ? "👨" : "👩");
                string ageText = Age > 0 ? Age + " лет" : "возраст не указан";
                string weightText = WeightKg > 0 ? WeightKg.ToString("F0") + " кг" : "вес не указан";
                int allergyCount = Allergies != null ? Allergies.Count : 0;
                string allergyText = allergyCount > 0 ? " · аллергий: " + allergyCount : "";
                return who + " " + ageText + " · " + weightText + allergyText;
            }
        }

        public bool IsValid
        {
            get { return Age > 0 && WeightKg > 0 && (IsChild || HeightCm > 0); }
        }
    }

    public static class FamilyHelper
    {
        public static List<AllergyType> UnionAllergies(List<FamilyMember> family)
        {
            var set = new HashSet<AllergyType>();
            if (family == null) return new List<AllergyType>();
            foreach (var m in family)
                if (m.Allergies != null)
                    foreach (var a in m.Allergies) set.Add(a);
            return new List<AllergyType>(set);
        }

        public static DietType StrictestDiet(List<FamilyMember> family)
        {
            if (family == null) return DietType.None;
            bool vegan = false, vegetarian = false, halal = false, lactoseFree = false;
            bool lowCarb = false, highProtein = false;

            foreach (var m in family)
            {
                switch (m.Diet)
                {
                    case DietType.Vegan: vegan = true; break;
                    case DietType.Vegetarian: vegetarian = true; break;
                    case DietType.Halal: halal = true; break;
                    case DietType.LactoseFree: lactoseFree = true; break;
                    case DietType.LowCarb: lowCarb = true; break;
                    case DietType.HighProtein: highProtein = true; break;
                    case DietType.Soviet: break;
                }
            }

            if (vegan) return DietType.Vegan;
            if (vegetarian) return DietType.Vegetarian;
            if (halal) return DietType.Halal;
            if (lactoseFree) return DietType.LactoseFree;

            bool hasChild = false;
            foreach (var m in family) if (m.IsChild) hasChild = true;
            if (lowCarb && !hasChild) return DietType.LowCarb;
            if (highProtein && !hasChild) return DietType.HighProtein;
            return DietType.None;
        }

        public static string UnionExcluded(List<FamilyMember> family)
        {
            if (family == null) return "";
            var set = new HashSet<string>();
            foreach (var m in family)
            {
                if (string.IsNullOrWhiteSpace(m.ExcludedProducts)) continue;
                foreach (var s in m.ExcludedProducts.Split(','))
                {
                    string t = s.Trim().ToLower();
                    if (t.Length > 0) set.Add(t);
                }
            }
            return string.Join(", ", set);
        }

        public static int ChildCount(List<FamilyMember> family)
        {
            if (family == null) return 0;
            int n = 0;
            foreach (var m in family) if (m.IsChild) n++;
            return n;
        }

        // ОБЪЕДИНЕНИЕ ВКУСОВ СЕМЬИ
        // Нелюбимое любым членом — исключаем для всех
        // Любимое хотя бы одним — учитываем
        public static TasteProfile MergeTastes(List<FamilyMember> family, TasteProfile primary)
        {
            var merged = new TasteProfile();
            if (primary != null)
            {
                if (primary.LikedCategories != null)
                    merged.LikedCategories.AddRange(primary.LikedCategories);
                if (primary.DislikedCategories != null)
                    merged.DislikedCategories.AddRange(primary.DislikedCategories);
                if (primary.OftenCategories != null)
                    merged.OftenCategories.AddRange(primary.OftenCategories);
                if (primary.RarelyCategories != null)
                    merged.RarelyCategories.AddRange(primary.RarelyCategories);
                if (primary.DislikedRecipeIds != null)
                    merged.DislikedRecipeIds.AddRange(primary.DislikedRecipeIds);
                merged.SurveyCompleted = primary.SurveyCompleted;
            }

            if (family == null) return merged;

            var liked = new HashSet<DishCategory>(merged.LikedCategories);
            var disliked = new HashSet<DishCategory>(merged.DislikedCategories);
            var often = new HashSet<DishCategory>(merged.OftenCategories);
            var rarely = new HashSet<DishCategory>(merged.RarelyCategories);
            var dislikedIds = new HashSet<int>(merged.DislikedRecipeIds);

            foreach (var m in family)
            {
                if (m.IsPrimary || m.Taste == null) continue;

                if (m.Taste.DislikedCategories != null)
                    foreach (var c in m.Taste.DislikedCategories) disliked.Add(c);
                if (m.Taste.LikedCategories != null)
                    foreach (var c in m.Taste.LikedCategories) liked.Add(c);
                if (m.Taste.OftenCategories != null)
                    foreach (var c in m.Taste.OftenCategories) often.Add(c);
                if (m.Taste.RarelyCategories != null)
                    foreach (var c in m.Taste.RarelyCategories) rarely.Add(c);
                if (m.Taste.DislikedRecipeIds != null)
                    foreach (var id in m.Taste.DislikedRecipeIds) dislikedIds.Add(id);
            }

            // Конфликт: если кто-то не любит — убираем из любимых
            foreach (var d in disliked) liked.Remove(d);

            merged.LikedCategories = new List<DishCategory>(liked);
            merged.DislikedCategories = new List<DishCategory>(disliked);
            merged.OftenCategories = new List<DishCategory>(often);
            merged.RarelyCategories = new List<DishCategory>(rarely);
            merged.DislikedRecipeIds = new List<int>(dislikedIds);
            return merged;
        }
    }
}