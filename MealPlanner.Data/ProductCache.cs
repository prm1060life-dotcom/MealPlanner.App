using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SQLite;
using MealPlanner.Core;

namespace MealPlanner.Data
{
    [Table("products")]
    public class ProductRow
    {
        [PrimaryKey]
        public string Id { get; set; }

        public string Name { get; set; }
        public string Canonical { get; set; }
        public string Category { get; set; }
        public double PricePerKg { get; set; }
        public double Price { get; set; }
        public double WeightGrams { get; set; }
        public string Unit { get; set; }
        public string Url { get; set; }
        public long UpdatedTicks { get; set; }
    }

    [Table("meta")]
    public class MetaRow
    {
        [PrimaryKey]
        public string Key { get; set; }
        public string Value { get; set; }
    }

    public class ProductCache
    {
        private readonly string _dbPath;
        private SQLiteConnection _db;
        private List<CachedProduct> _memory;
        private readonly object _lock = new object();

        public ProductCache(string dbPath)
        {
            _dbPath = dbPath;
            Init();
        }

        private void Init()
        {
            try
            {
                var dir = Path.GetDirectoryName(_dbPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                _db = new SQLiteConnection(_dbPath);
                _db.CreateTable<ProductRow>();
                _db.CreateTable<MetaRow>();
            }
            catch
            {
                _db = null;
            }
        }

        private void EnsureLoaded()
        {
            if (_memory != null) return;
            lock (_lock)
            {
                if (_memory != null) return;
                var list = new List<CachedProduct>();
                try
                {
                    if (_db != null)
                    {
                        var rows = _db.Table<ProductRow>().ToList();
                        foreach (var r in rows)
                        {
                            list.Add(new CachedProduct
                            {
                                Id = r.Id,
                                Name = r.Name ?? "",
                                Canonical = r.Canonical ?? "",
                                Category = r.Category ?? "",
                                PricePerKg = (decimal)r.PricePerKg,
                                Price = (decimal)r.Price,
                                WeightGrams = r.WeightGrams,
                                Unit = r.Unit ?? "",
                                Url = r.Url ?? "",
                                UpdatedAt = new DateTime(r.UpdatedTicks)
                            });
                        }
                    }
                }
                catch { }
                _memory = list;
            }
        }

        public int Count()
        {
            EnsureLoaded();
            return _memory.Count;
        }

        public DateTime? LastUpdate()
        {
            EnsureLoaded();
            if (_memory.Count == 0) return null;
            DateTime max = DateTime.MinValue;
            foreach (var p in _memory)
                if (p.UpdatedAt > max) max = p.UpdatedAt;
            return max == DateTime.MinValue ? (DateTime?)null : max;
        }

        public List<CachedProduct> GetAll()
        {
            EnsureLoaded();
            return _memory.ToList();
        }

        public bool HasProduct(string canonical)
        {
            if (string.IsNullOrWhiteSpace(canonical)) return false;
            EnsureLoaded();
            string c = canonical.ToLower().Trim();
            foreach (var p in _memory)
                if (p.Canonical == c) return true;
            return false;
        }

        public CachedProduct FindByCanonical(string canonical)
        {
            if (string.IsNullOrWhiteSpace(canonical)) return null;
            EnsureLoaded();
            string c = canonical.ToLower().Trim();

            CachedProduct best = null;
            foreach (var p in _memory)
            {
                if (p.Canonical != c) continue;
                if (best == null || p.PricePerKg < best.PricePerKg) best = p;
            }
            return best;
        }

        public List<CachedProduct> FindAll(string canonical)
        {
            EnsureLoaded();
            if (string.IsNullOrWhiteSpace(canonical)) return new List<CachedProduct>();
            string c = canonical.ToLower().Trim();
            return _memory.Where(p => p.Canonical == c).ToList();
        }

        public void SaveProducts(List<CachedProduct> products)
        {
            if (products == null || products.Count == 0) return;
            EnsureLoaded();

            lock (_lock)
            {
                try
                {
                    if (_db != null) _db.BeginTransaction();

                    foreach (var p in products)
                    {
                        if (p == null || string.IsNullOrWhiteSpace(p.Name)) continue;

                        if (string.IsNullOrEmpty(p.Id))
                            p.Id = MakeId(p.Name, p.WeightGrams);
                        if (string.IsNullOrEmpty(p.Canonical))
                            p.Canonical = IngredientNormalizer.Normalize(p.Name);
                        if (p.UpdatedAt == default(DateTime))
                            p.UpdatedAt = DateTime.Now;

                        // пересчитываем цену за кг если не задана
                        if (p.PricePerKg <= 0 && p.Price > 0 && p.WeightGrams > 0)
                            p.PricePerKg = Math.Round(p.Price / (decimal)(p.WeightGrams / 1000.0), 2);

                        var row = new ProductRow
                        {
                            Id = p.Id,
                            Name = p.Name,
                            Canonical = p.Canonical,
                            Category = p.Category ?? "",
                            PricePerKg = (double)p.PricePerKg,
                            Price = (double)p.Price,
                            WeightGrams = p.WeightGrams,
                            Unit = p.Unit ?? "",
                            Url = p.Url ?? "",
                            UpdatedTicks = p.UpdatedAt.Ticks
                        };

                        if (_db != null) _db.InsertOrReplace(row);

                        // обновляем память
                        int idx = _memory.FindIndex(x => x.Id == p.Id);
                        if (idx >= 0) _memory[idx] = p;
                        else _memory.Add(p);
                    }

                    if (_db != null)
                    {
                        _db.Commit();
                        SetMeta("last_update", DateTime.Now.Ticks.ToString());
                    }
                }
                catch
                {
                    try { if (_db != null) _db.Rollback(); } catch { }
                }
            }
        }

        private static string MakeId(string name, double weight)
        {
            string basis = (name ?? "").ToLower().Trim() + "|" + weight.ToString("F0");
            unchecked
            {
                int hash = 17;
                foreach (char ch in basis) hash = hash * 31 + ch;
                return "p" + Math.Abs(hash).ToString();
            }
        }

        private void SetMeta(string key, string value)
        {
            try
            {
                if (_db == null) return;
                _db.InsertOrReplace(new MetaRow { Key = key, Value = value });
            }
            catch { }
        }

        public string GetMeta(string key)
        {
            try
            {
                if (_db == null) return null;
                var row = _db.Find<MetaRow>(key);
                return row != null ? row.Value : null;
            }
            catch { return null; }
        }

        public void Clear()
        {
            lock (_lock)
            {
                try
                {
                    if (_db != null) _db.DeleteAll<ProductRow>();
                    if (_memory != null) _memory.Clear();
                }
                catch { }
            }
        }

        // Удалить устаревшие записи (старше N дней)
        public void Cleanup(int olderThanDays)
        {
            lock (_lock)
            {
                try
                {
                    EnsureLoaded();
                    var cutoff = DateTime.Now.AddDays(-olderThanDays);
                    var old = _memory.Where(p => p.UpdatedAt < cutoff).ToList();
                    foreach (var p in old)
                    {
                        if (_db != null) _db.Delete<ProductRow>(p.Id);
                        _memory.Remove(p);
                    }
                }
                catch { }
            }
        }

        public Dictionary<string, int> StatsByCategory()
        {
            EnsureLoaded();
            var dict = new Dictionary<string, int>();
            foreach (var p in _memory)
            {
                string cat = string.IsNullOrEmpty(p.Category) ? "прочее" : p.Category;
                if (!dict.ContainsKey(cat)) dict[cat] = 0;
                dict[cat]++;
            }
            return dict;
        }
    }
}