using System;

namespace MealPlanner.Core
{
    public class CachedProduct
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string Canonical { get; set; } = "";
        public string Category { get; set; } = "";

        public decimal PricePerKg { get; set; }
        public decimal Price { get; set; }
        public double WeightGrams { get; set; }
        public string Unit { get; set; } = "";
        public string Url { get; set; } = "";
        public DateTime UpdatedAt { get; set; } = DateTime.Now;

        public double WeightOrVolume
        {
            get { return WeightGrams; }
            set { WeightGrams = value; }
        }

        public ProductKind KindEnum
        {
            get { return IngredientNormalizer.DetectKind(Name); }
            set { }
        }

        public bool HasDiscount { get; set; }
        public decimal DiscountPrice { get; set; }

        public decimal EffectivePrice
        {
            get { return HasDiscount && DiscountPrice > 0 ? DiscountPrice : Price; }
        }

        public decimal EffectivePricePerKg
        {
            get
            {
                if (WeightGrams <= 0) return 0;
                return Math.Round(EffectivePrice / (decimal)(WeightGrams / 1000.0), 2);
            }
        }

        public string PriceText
        {
            get
            {
                decimal p = EffectivePricePerKg;
                if (p <= 0) return "—";
                string t = p.ToString("F2") + " р/кг";
                if (HasDiscount) t += " 🔥";
                return t;
            }
        }

        public string DisplayText
        {
            get
            {
                string pricePart = HasDiscount && DiscountPrice > 0
                    ? DiscountPrice.ToString("F2") + " р (" + Price.ToString("F2") + ")"
                    : Price.ToString("F2") + " р";

                if (WeightGrams >= 1000)
                    return Name + " · " + pricePart + " / " +
                           (WeightGrams / 1000).ToString("0.##") + " кг";
                return Name + " · " + pricePart + " / " +
                       WeightGrams.ToString("F0") + " г";
            }
        }
    }
}