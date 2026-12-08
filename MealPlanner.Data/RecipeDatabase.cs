using System.Collections.Generic;
using System.Threading.Tasks;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    /// <summary>
    /// Публичный API для доступа к рецептам.
    /// При первом обращении генерирует базу через RecipeGenerator и кэширует в памяти.
    /// В будущем может быть заменён на чтение из SQLite без изменения вызывающего кода.
    /// </summary>
    public static class RecipeDatabase
    {
        private static List<Recipe> _all;
        private static readonly object _lock = new object();

        /// <summary>
        /// Получить все рецепты. Потокобезопасно. Результат кэшируется.
        /// </summary>
        public static List<Recipe> GetAll()
        {
            if (_all != null) return _all;
            lock (_lock)
            {
                if (_all != null) return _all;
                _all = RecipeGenerator.GenerateAll();
                return _all;
            }
        }

        /// <summary>
        /// Синхронный прогрев кэша. Вызывать из Task.Run в фоне.
        /// </summary>
        public static void Warmup()
        {
            GetAll();
        }

        /// <summary>
        /// Асинхронный прогрев кэша.
        /// </summary>
        public static Task WarmupAsync()
        {
            return Task.Run(() => GetAll());
        }

        /// <summary>
        /// Сбросить кэш (например, после обновления базы).
        /// </summary>
        public static void InvalidateCache()
        {
            lock (_lock)
            {
                _all = null;
            }
        }

        /// <summary>
        /// Количество рецептов в базе.
        /// </summary>
        public static int Count()
        {
            return GetAll().Count;
        }
    }
}