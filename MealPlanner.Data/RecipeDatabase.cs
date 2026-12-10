using System.Collections.Generic;
using System.Threading.Tasks;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    public static class RecipeDatabase
    {
        private static RecipeStore _store;
        private static List<Recipe> _all;
        private static readonly object _lock = new object();

        /// Подключить готовую БД. Вызывается один раз при старте.
        public static void Init(string dbPath)
        {
            lock (_lock)
            {
                if (_store != null) return;
                _store = new RecipeStore(dbPath);
            }
        }

        public static List<Recipe> GetAll()
        {
            if (_all != null) return _all;
            lock (_lock)
            {
                if (_all != null) return _all;
                _all = _store != null
                    ? _store.GetAll()                 // чтение готовой БД ~0.2 сек
                    : RecipeGenerator.GenerateAll();  // fallback если Init не вызван
                return _all;
            }
        }

        public static void Warmup() { GetAll(); }

        public static Task WarmupAsync() { return Task.Run(() => GetAll()); }

        public static int Count() { return GetAll().Count; }

        public static void InvalidateCache()
        {
            lock (_lock) { _all = null; }
        }
    }
}