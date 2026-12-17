using System;

namespace MealPlanner.Services
{
    public partial class ShoppingItem
    {
        public double BoughtGrams { get; set; }

        public double RemainingGrams
        {
            get { return Math.Max(0, BuyGrams - BoughtGrams); }
        }

        public bool IsFullyBought
        {
            get { return BuyGrams > 0.5 && BoughtGrams >= BuyGrams - 0.5; }
        }

        public bool HasPacks
        {
            get { return Packs > 0 && !FullyFromPantry; }
        }

        public int PacksLeft
        {
            get
            {
                if (FullyFromPantry || IsFullyBought) return 0;
                if (Packs <= 0) return RemainingGrams > 0.5 ? 1 : 0;
                double pack = BuyGrams / Packs;
                return (int)Math.Ceiling(RemainingGrams / pack);
            }
        }

        public decimal CostLeft
        {
            get
            {
                if (FullyFromPantry || IsFullyBought) return 0m;
                if (Packs <= 0) return EstimatedCost;
                decimal perPack = EstimatedCost / Packs;
                return Math.Round(perPack * PacksLeft, 2);
            }
        }

        private static string FormatGrams(double v)
        {
            return v >= 1000 ? (v / 1000.0).ToString("0.##") + " кг" : v.ToString("F0") + " г";
        }

        public string AmountLeftText
        {
            get { return FormatGrams(RemainingGrams); }
        }

        public string BuyText
        {
            get
            {
                if (FullyFromPantry) return "✓ есть дома";
                if (IsFullyBought) return "куплено ✓";
                string s = "осталось " + FormatGrams(RemainingGrams);
                if (BoughtGrams > 0.5) s += " · взято " + FormatGrams(BoughtGrams);
                return s;
            }
        }

        public string CostLeftText
        {
            get
            {
                if (FullyFromPantry || IsFullyBought) return "✓";
                return CostLeft > 0 ? CostLeft.ToString("F2") + " р." : "—";
            }
        }

        public string PacksLeftText
        {
            get
            {
                if (FullyFromPantry) return "из моих продуктов";
                int n = PacksLeft;
                if (n <= 0) return "";
                string s = "×" + n + " уп.";
                if (HasDiscount) s += " 🏷";
                return s;
            }
        }
    }
}