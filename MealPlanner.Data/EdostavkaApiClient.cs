using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    /// <summary>
    /// Клиент цен e-dostavka.by — работает ТОЛЬКО с локальной БД prices.db.
    /// Сетевые запросы полностью удалены (Cloudflare блокирует, используем предгенерированную базу).
    /// </summary>
    public class EdostavkaApiClient
    {
        private readonly ProductCache _cache;

        public EdostavkaApiClient(string dbPath)
        {
            if (string.IsNullOrWhiteSpace(dbPath))
                throw new ArgumentNullException(nameof(dbPath));

            _cache = new ProductCache(dbPath);
        }

        /// <summary>
        /// Возвращает все товары из локальной базы.
        /// Категория игнорируется — база уже содержит все категории.
        /// </summary>
        public Task<List<CachedProduct>> GetProductsAsync(string category = null)
        {
            // Читаем только из БД, без сети
            var all = _cache.GetAll();

            if (!string.IsNullOrWhiteSpace(category))
            {
                string cat = category.ToLower().Trim();
                var filtered = new List<CachedProduct>();
                foreach (var p in all)
                {
                    if (!string.IsNullOrEmpty(p.Category) &&
                        p.Category.ToLower().Trim() == cat)
                    {
                        filtered.Add(p);
                    }
                }
                return Task.FromResult(filtered);
            }

            return Task.FromResult(all);
        }

        /// <summary>
        /// Поиск товара по каноническому имени ингредиента.
        /// </summary>
        public CachedProduct FindByCanonical(string canonical)
        {
            return _cache.FindByCanonical(canonical);
        }

        /// <summary>
        /// Проверка наличия товара в базе.
        /// </summary>
        public bool HasProduct(string canonical)
        {
            return _cache.HasProduct(canonical);
        }

        /// <summary>
        /// Количество товаров в локальной базе.
        /// </summary>
        public int Count()
        {
            return _cache.Count();
        }

        /// <summary>
        /// Дата последнего обновления базы (из метаданных prices.db).
        /// </summary>
        public DateTime? LastUpdate()
        {
            return _cache.LastUpdate();
        }

        /// <summary>
        /// Статистика по категориям в локальной базе.
        /// </summary>
        public Dictionary<string, int> StatsByCategory()
        {
            return _cache.StatsByCategory();
        }
    }
}