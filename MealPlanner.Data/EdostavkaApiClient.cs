using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    /// <summary>
    /// Клиент цен — работает ТОЛЬКО с локальной БД prices.db.
    /// Сетевые запросы удалены.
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

        public Task<List<CachedProduct>> GetProductsAsync(string category = null)
        {
            var all = _cache.GetAll();
            if (!string.IsNullOrWhiteSpace(category))
            {
                string cat = category.ToLower().Trim();
                var filtered = new List<CachedProduct>();
                foreach (var p in all)
                {
                    if (!string.IsNullOrEmpty(p.Category) &&
                        p.Category.ToLower().Trim() == cat)
                        filtered.Add(p);
                }
                return Task.FromResult(filtered);
            }
            return Task.FromResult(all);
        }

        public CachedProduct FindByCanonical(string canonical) => _cache.FindByCanonical(canonical);
        public bool HasProduct(string canonical) => _cache.HasProduct(canonical);
        public int Count() => _cache.Count();
        public DateTime? LastUpdate() => _cache.LastUpdate();
        public Dictionary<string, int> StatsByCategory() => _cache.StatsByCategory();
    }
}