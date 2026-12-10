using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MealPlanner.Core;
using SQLite;

namespace MealPlanner.Data
{
    [Table("recipes")]
    public class RecipeRow
    {
        [PrimaryKey]
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Instructions { get; set; } = "";
        public int CookTimeMinutes { get; set; }
        public int Portions { get; set; } = 1;
        public double Calories { get; set; }
        public double Proteins { get; set; }
        public double Fats { get; set; }
        public double Carbs { get; set; }
        public bool HasAllergens { get; set; }
        public string SuitableDietsJson { get; set; } = "[]";
        public string IngredientsJson { get; set; } = "[]";
    }

    public class RecipeStore
    {
        private readonly string _dbPath;
        private SQLiteConnection _db;
        private List<Recipe> _cache;
        private readonly object _lock = new object();

        public RecipeStore(string dbPath) { _dbPath = dbPath; }

        private void EnsureDb()
        {
            if (_db != null) return;
            lock (_lock)
            {
                if (_db != null) return;
                var dir = Path.GetDirectoryName(_dbPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                _db = new SQLiteConnection(_dbPath);
                _db.CreateTable<RecipeRow>();
            }
        }

        public int Count()
        {
            EnsureDb();
            return _db.Table<RecipeRow>().Count();
        }

        /// Заполнить БД из генератора — используется ТОЛЬКО в DbBuilder на ПК
        public void Seed()
        {
            EnsureDb();
            var generated = RecipeGenerator.GenerateAll();
            lock (_lock)
            {
                _db.BeginTransaction();
                foreach (var r in generated) _db.Insert(ToRow(r));
                _db.Commit();
            }
        }

        public List<Recipe> GetAll()
        {
            if (_cache != null) return _cache;
            lock (_lock)
            {
                if (_cache != null) return _cache;
                EnsureDb();
                _cache = _db.Table<RecipeRow>().ToList().Select(FromRow).ToList();
                return _cache;
            }
        }

        private static RecipeRow ToRow(Recipe r)
        {
            var diets = r.SuitableDiets != null && r.SuitableDiets.Count > 0
                ? Newtonsoft.Json.JsonConvert.SerializeObject(r.SuitableDiets.Select(d => d.ToString()).ToList())
                : "[]";

            var ings = r.Ingredients != null
                ? Newtonsoft.Json.JsonConvert.SerializeObject(r.Ingredients.Select(i => new IngredientDto
                {
                    ProductName = i.ProductName,
                    AmountGrams = i.AmountGrams,
                    IsOptional = i.IsOptional
                }).ToList())
                : "[]";

            return new RecipeRow
            {
                Id = r.Id,
                Title = r.Title ?? "",
                Instructions = r.Instructions ?? "",
                CookTimeMinutes = r.CookTimeMinutes,
                Portions = r.Portions > 0 ? r.Portions : 1,
                Calories = r.Calories,
                Proteins = r.Proteins,
                Fats = r.Fats,
                Carbs = r.Carbs,
                HasAllergens = r.ContainsAllergens != null && r.ContainsAllergens.Count > 0,
                SuitableDietsJson = diets,
                IngredientsJson = ings
            };
        }

        private static Recipe FromRow(RecipeRow row)
        {
            var r = new Recipe
            {
                Id = row.Id,
                Title = row.Title,
                Instructions = row.Instructions,
                CookTimeMinutes = row.CookTimeMinutes,
                Portions = row.Portions > 0 ? row.Portions : 1,
                Calories = row.Calories,
                Proteins = row.Proteins,
                Fats = row.Fats,
                Carbs = row.Carbs,
                Ingredients = ParseIngredients(row.IngredientsJson)
            };

            if (!string.IsNullOrEmpty(row.SuitableDietsJson) && row.SuitableDietsJson != "[]")
            {
                try
                {
                    var ds = Newtonsoft.Json.JsonConvert.DeserializeObject<List<string>>(row.SuitableDietsJson);
                    if (ds != null)
                        foreach (var s in ds)
                        {
                            DietType dt;
                            if (Enum.TryParse(s, out dt)) r.SuitableDiets.Add(dt);
                        }
                }
                catch { }
            }

            // аллергены пересчитываем из ингредиентов — быстро, без БД
            r.ContainsAllergens = AllergyInfo.DetectInRecipe(r);
            return r;
        }

        private static List<Ingredient> ParseIngredients(string json)
        {
            var list = new List<Ingredient>();
            if (string.IsNullOrEmpty(json) || json == "[]") return list;
            try
            {
                var parsed = Newtonsoft.Json.JsonConvert.DeserializeObject<List<IngredientDto>>(json);
                if (parsed != null)
                    foreach (var d in parsed)
                        list.Add(new Ingredient
                        {
                            ProductName = d.ProductName ?? "",
                            AmountGrams = d.AmountGrams,
                            IsOptional = d.IsOptional
                        });
            }
            catch { }
            return list;
        }

        private class IngredientDto
        {
            public string ProductName { get; set; }
            public double AmountGrams { get; set; }
            public bool IsOptional { get; set; }
        }

        public void Close()
        {
            lock (_lock)
            {
                _cache = null;
                if (_db != null) { _db.Close(); _db = null; }
            }
        }
    }
}