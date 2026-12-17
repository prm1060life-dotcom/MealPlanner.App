using System;
using System.Collections.Generic;
using System.Linq;

namespace MealPlanner.Core
{
    public class WeightEntry
    {
        public DateTime Date { get; set; }
        public double Kg { get; set; }
    }

    public class WaterDay
    {
        public DateTime Date { get; set; }
        public double Ml { get; set; }
    }

    public static class HabitsHelper
    {
        public static void AddWeight(UserProfile p, double kg)
        {
            if (p.WeightLog == null) p.WeightLog = new List<WeightEntry>();
            var ex = p.WeightLog.FirstOrDefault(w => w.Date.Date == DateTime.Today);
            if (ex != null) ex.Kg = kg;
            else p.WeightLog.Add(new WeightEntry { Date = DateTime.Today, Kg = kg });
            p.WeightLog = p.WeightLog.OrderBy(w => w.Date).ToList();
            if (p.WeightLog.Count > 365) p.WeightLog.RemoveAt(0);

            p.WeightKg = kg;
            if (p.Family != null)
            {
                var pr = p.Family.Find(m => m.IsPrimary);
                if (pr != null) pr.WeightKg = kg;
            }
        }

        public static double WaterToday(UserProfile p)
        {
            if (p.WaterLog == null) return 0;
            var d = p.WaterLog.FirstOrDefault(w => w.Date.Date == DateTime.Today);
            return d != null ? d.Ml : 0;
        }

        public static void AddWater(UserProfile p, double ml)
        {
            if (p.WaterLog == null) p.WaterLog = new List<WaterDay>();
            var d = p.WaterLog.FirstOrDefault(w => w.Date.Date == DateTime.Today);
            if (d == null)
            {
                d = new WaterDay { Date = DateTime.Today, Ml = 0 };
                p.WaterLog.Add(d);
            }
            d.Ml = Math.Max(0, d.Ml + ml);
            if (p.WaterLog.Count > 60) p.WaterLog.RemoveAt(0);
        }

        public static double Bmi(UserProfile p)
        {
            if (p.HeightCm <= 0 || p.WeightKg <= 0) return 0;
            double h = p.HeightCm / 100.0;
            return Math.Round(p.WeightKg / (h * h), 1);
        }

        public static string BmiText(double bmi)
        {
            if (bmi <= 0) return "";
            if (bmi < 18.5) return "ниже нормы";
            if (bmi < 25) return "норма";
            if (bmi < 30) return "избыточный вес";
            return "ожирение";
        }

        public static string WeightDeltaText(UserProfile p)
        {
            if (p.WeightLog == null || p.WeightLog.Count < 2) return "";
            var last = p.WeightLog[p.WeightLog.Count - 1];
            var first = p.WeightLog[0];
            double d = last.Kg - first.Kg;
            string sign = d > 0 ? "+" : "";
            return sign + d.ToString("0.#") + " кг с " + first.Date.ToString("dd.MM");
        }

        public static int WaterGoalMl(UserProfile p)
        {
            int goal = (int)Math.Round(p.WeightKg * 30 / 250.0) * 250;
            if (goal < 1500) goal = 1500;
            if (goal > 4000) goal = 4000;
            return goal;
        }
    }
}