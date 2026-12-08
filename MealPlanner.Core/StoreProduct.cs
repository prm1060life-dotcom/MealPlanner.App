using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public class StoreProduct
    {
        public string ExternalId { get; set; }
        public string Name { get; set; }
        public string Brand { get; set; }
        public string Country { get; set; }
        public decimal Price { get; set; }
        public decimal? OldPrice { get; set; }
        public int DiscountPercent { get; set; }
        public string Unit { get; set; }
        public double WeightOrVolume { get; set; }
        public string Url { get; set; }
        public string ImageUrl { get; set; }
        public int CategoryId { get; set; }
        public DateTime ParsedAt { get; set; }
        public ProductKind Kind { get; set; } = ProductKind.Fresh;

        // Цена за кг/л из API (measurePrice) — надёжнее своего расчёта
        public decimal ApiMeasurePrice { get; set; }

        // Метки диет из icons: "Халяль", "Без лактозы"
        public List<string> Labels { get; set; } = new List<string>();

        public double Rating { get; set; }
        public int RatingCount { get; set; }
        public int AvailableCount { get; set; }
        public int Popularity { get; set; }

        public decimal PricePerUnit
        {
            get
            {
                if (ApiMeasurePrice > 0) return ApiMeasurePrice;
                if (WeightOrVolume <= 0) return Price;
                return Math.Round(Price / (decimal)WeightOrVolume, 2);
            }
        }

        public bool HasLabel(string label)
        {
            if (Labels == null) return false;
            foreach (var l in Labels)
                if (string.Equals(l, label, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}