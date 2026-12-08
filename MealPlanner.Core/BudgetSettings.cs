using System;

namespace MealPlanner.Core
{
    public class BudgetSettings
    {
        public PlanPeriod Period { get; set; } = PlanPeriod.Week;
        public decimal Amount { get; set; }   // BYN на выбранный период

        public decimal GetDailyBudget()
        {
            switch (Period)
            {
                case PlanPeriod.Day: return Amount;
                case PlanPeriod.Week: return Math.Round(Amount / 7m, 2);
                case PlanPeriod.Month: return Math.Round(Amount / 30m, 2);
                default: return Amount;
            }
        }
    }
}