using System;
using System.Collections.Generic;

namespace MealPlanner.Core
{
    public enum MeasureUnit { Gram, Kilogram, Piece, Milliliter, Liter }

    public static class Units
    {
        // Средний вес одной штуки для разных продуктов (грамм)
        private static readonly Dictionary<string, double> PieceWeight =
            new Dictionary<string, double>
        {
            { "яйцо", 50 },
            { "картофель", 120 },
            { "морковь", 100 },
            { "лук", 90 },
            { "чеснок", 30 },
            { "огурец", 120 },
            { "помидор", 130 },
            { "яблоко", 180 },
            { "банан", 120 },
            { "груша", 170 },
            { "апельсин", 200 },
            { "лимон", 100 },
            { "свекла", 200 },
            { "капуста", 1500 },
            { "хлеб", 400 },
            { "сыр", 200 },
            { "перец", 130 },
            { "тыква", 3000 }
        };

        public static string Title(MeasureUnit u)
        {
            switch (u)
            {
                case MeasureUnit.Gram: return "г";
                case MeasureUnit.Kilogram: return "кг";
                case MeasureUnit.Piece: return "шт";
                case MeasureUnit.Milliliter: return "мл";
                case MeasureUnit.Liter: return "л";
                default: return "г";
            }
        }

        public static double PieceWeightFor(string canonical)
        {
            if (string.IsNullOrEmpty(canonical)) return 50;
            double w;
            return PieceWeight.TryGetValue(canonical.ToLower(), out w) ? w : 50;
        }

        // Конвертация в граммы (внутренняя единица хранения)
        public static double ToGrams(double value, MeasureUnit unit, string canonical)
        {
            switch (unit)
            {
                case MeasureUnit.Kilogram: return value * 1000.0;
                case MeasureUnit.Liter: return value * 1000.0;      // для жидкостей ~1:1
                case MeasureUnit.Milliliter: return value;
                case MeasureUnit.Piece: return value * PieceWeightFor(canonical);
                default: return value;
            }
        }

        // Из граммов в выбранную единицу
        public static double FromGrams(double grams, MeasureUnit unit, string canonical)
        {
            switch (unit)
            {
                case MeasureUnit.Kilogram: return grams / 1000.0;
                case MeasureUnit.Liter: return grams / 1000.0;
                case MeasureUnit.Milliliter: return grams;
                case MeasureUnit.Piece:
                    double pw = PieceWeightFor(canonical);
                    return pw > 0 ? grams / pw : grams;
                default: return grams;
            }
        }

        // Какие единицы уместны для продукта
        public static MeasureUnit[] AvailableFor(string canonical)
        {
            if (string.IsNullOrEmpty(canonical))
                return new[] { MeasureUnit.Gram, MeasureUnit.Kilogram };

            string c = canonical.ToLower();

            // Жидкости
            if (c == "молоко" || c == "кефир" || c == "сливки" || c == "йогурт" ||
                c == "растительное масло" || c == "оливковое масло")
                return new[] { MeasureUnit.Milliliter, MeasureUnit.Liter, MeasureUnit.Gram, MeasureUnit.Kilogram };

            // Штучные
            if (PieceWeight.ContainsKey(c))
                return new[] { MeasureUnit.Gram, MeasureUnit.Kilogram, MeasureUnit.Piece };

            return new[] { MeasureUnit.Gram, MeasureUnit.Kilogram };
        }

        // Единица по умолчанию для продукта
        public static MeasureUnit DefaultFor(string canonical)
        {
            if (string.IsNullOrEmpty(canonical)) return MeasureUnit.Gram;
            string c = canonical.ToLower();
            if (c == "яйцо") return MeasureUnit.Piece;
            if (c == "молоко" || c == "кефир" || c == "сливки") return MeasureUnit.Liter;
            return MeasureUnit.Gram;
        }

        // Подсказка о весе штуки
        public static string PieceHint(string canonical)
        {
            double w = PieceWeightFor(canonical);
            return "1 шт ≈ " + w.ToString("F0") + " г";
        }
    }
}