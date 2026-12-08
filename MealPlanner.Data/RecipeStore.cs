using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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
        public bool ContainsAllergens { get; set; }
        public string SuitableDietsJson { get; set; } = "[]";
        public string IngredientsJson { get; set; } = "[]";
    }

    public class RecipeStore
    {
        private readonly string _dbPath;
        private SQLiteConnection _db;
        private List<Recipe> _cache;
        private readonly object _lock = new object();

        public RecipeStore(string dbPath)
        {
            _dbPath = dbPath;
        }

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

        /// Заполнить БД из генератора (вызывается один раз)
        public void SeedIfNeeded()
        {
            EnsureDb();
            if (_db.Table<RecipeRow>().Count() > 0) return;

            var generated = RecipeGenerator.GenerateAll();

            lock (_lock)
            {
                _db.BeginTransaction();
                foreach (var r in generated)
                {
                    var row = ToRow(r);
                    _db.Insert(row);
                }
                _db.Commit();
            }
        }

        /// Асинхронное заполнение для фона
        public Task SeedIfNeededAsync()
        {
            return Task.Run(() => SeedIfNeeded());
        }

        /// Получить все рецепты (с кэшированием)
        public List<Recipe> GetAll()
        {
            if (_cache != null) return _cache;
            lock (_lock)
            {
                if (_cache != null) return _cache;
                EnsureDb();
                var rows = _db.Table<RecipeRow>().ToList();
                _cache = rows.Select(FromRow).ToList();
                return _cache;
            }
        }

        public Task<List<Recipe>> GetAllAsync()
        {
            return Task.Run(() => GetAll());
        }

        // === Маппинг Recipe -> RecipeRow ===
        private static RecipeRow ToRow(Recipe r)
        {
            var diets = r.SuitableDiets != null
                ? "[" + string.Join(",", r.SuitableDiets.Select(d => "\"" + d + "\"")) + "]"
                : "[]";

            var ings = r.Ingredients != null
                ? "[" + string.Join(",", r.Ingredients.Select(i =>
                    "{\"ProductName\":\"" + Escape(i.ProductName) + "\"," +
                    "\"AmountGrams\":" + i.AmountGrams.ToString("F1") + "," +
                    "\"IsOptional\":" + (i.IsOptional ? "true" : "false") + "}")) + "]"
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
                ContainsAllergens = r.ContainsAllergens != null && r.ContainsAllergens.Count > 0,
                SuitableDietsJson = diets,
                IngredientsJson = ings
            };
        }

        // === Маппинг RecipeRow -> Recipe ===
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

            // Парсим диеты
            if (!string.IsNullOrEmpty(row.SuitableDietsJson) && row.SuitableDietsJson != "[]")
            {
                try
                {
                    var dietStrings = Newtonsoft.Json.JsonConvert.DeserializeObject<List<string>>(row.SuitableDietsJson);
                    if (dietStrings != null)
                        foreach (var ds in dietStrings)
                            if (Enum.TryParse<DietType>(ds, out var dt))
                                r.SuitableDiets.Add(dt);
                }
                catch { }
            }
            // Пересчитываем аллергены на основе ингредиентов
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
                    foreach (var dto in parsed)
                        list.Add(new Ingredient
                        {
                            ProductName = dto.ProductName ?? "",
                            AmountGrams = dto.AmountGrams,
                            IsOptional = dto.IsOptional
                        });
            }
            catch { }
            return list;
        }

        private static string Escape(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        // DTO для десериализации ингредиентов
        private class IngredientDto
        {
            public string ProductName { get; set; }
            public double AmountGrams { get; set; }
            public bool IsOptional { get; set; }
        }

        /// Сброс кэша (если нужно обновить данные)
        public void InvalidateCache()
        {
            lock (_lock) { _cache = null; }
        }

        /// Удалить БД (для полного пересоздания)
        public void DeleteDatabase()
        {
            lock (_lock)
            {
                _cache = null;
                _db?.Close();
                _db = null;
                if (File.Exists(_dbPath)) File.Delete(_dbPath);
            }
        }
    }
}