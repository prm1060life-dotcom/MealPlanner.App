using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MealPlanner.Core;
using MealPlanner.Data;
using MealPlanner.Services;

namespace MealPlanner.App.Services
{
    public static class WeekReminderService
    {
        // Проверить нужно ли напомнить о планировании
        public static bool ShouldRemind(UserProfile profile)
        {
            if (profile == null || !profile.WeekPlanningReminder) return false;
            if (!WeekHelper.IsPlanningDay) return false;

            var next = WeekHelper.NextWeekStart;
            var existing = WeekHelper.FindByStart(profile.PlannedWeeks, next);
            return existing == null;
        }

        // Автопланирование если пользователь не сделал сам
        public static async Task<bool> AutoPlanIfNeededAsync(UserProfile profile, ProfileStorage storage)
        {
            if (profile == null) return false;

            // Автосоставление в воскресенье вечером или в понедельник утром
            bool isDeadline = (WeekHelper.IsSunday && DateTime.Now.Hour >= 18) ||
                              (DateTime.Today.DayOfWeek == DayOfWeek.Monday && DateTime.Now.Hour < 12);
            if (!isDeadline) return false;

            var target = WeekHelper.IsSunday ? WeekHelper.NextWeekStart : WeekHelper.CurrentWeekStart;
            var existing = WeekHelper.FindByStart(profile.PlannedWeeks, target);
            if (existing != null) return false;

            try
            {
                
                var recipes = RecipeRepository.GetAll();
                var planner = new MenuPlanner();
                var plan = await Task.Run(() => planner.BuildPlanFrom(profile, target, 7, recipes));

                var pw = WeekHelper.FromPlan(plan, target, true);
                if (profile.PlannedWeeks == null) profile.PlannedWeeks = new List<PlannedWeek>();
                profile.PlannedWeeks.Add(pw);
                await storage.SaveProfileAsync(profile);
                return true;
            }
            catch { return false; }
        }

        // Отправить уведомление о планировании
        public static void SendPlanningNotification()
        {
#if ANDROID
            try
            {
                Platforms.Android.NotificationService.Show(
                    "Спланируй неделю 📅",
                    "Составь меню на следующую неделю, чтобы купить продукты заранее",
                    false);
            }
            catch { }
#endif
        }

        public static void SendAutoPlannedNotification(string range)
        {
#if ANDROID
            try
            {
                Platforms.Android.NotificationService.Show(
                    "Меню составлено автоматически 🤖",
                    "Неделя " + range + " запланирована. Проверь и купи продукты.",
                    false);
            }
            catch { }
#endif
        }

        // Планирование уведомлений на сб и вс
        public static void ScheduleWeekendReminders(int hour)
        {
#if ANDROID
            try
            {
                // Ближайшая суббота
                var today = DateTime.Today;
                int daysToSat = ((int)DayOfWeek.Saturday - (int)today.DayOfWeek + 7) % 7;
                var sat = today.AddDays(daysToSat).AddHours(hour);
                if (sat <= DateTime.Now) sat = sat.AddDays(7);

                var ctx = global::Android.App.Application.Context;
                var intent = new global::Android.Content.Intent(ctx, typeof(Platforms.Android.ReminderReceiver));
                intent.PutExtra(Platforms.Android.NotificationService.ExtraTitle, "Спланируй неделю 📅");
                intent.PutExtra(Platforms.Android.NotificationService.ExtraMessage,
                    "Составь меню на следующую неделю, чтобы купить продукты заранее");
                intent.PutExtra("hour", hour);
                intent.PutExtra("minute", 0);

                var flags = global::Android.OS.Build.VERSION.SdkInt >= global::Android.OS.BuildVersionCodes.S
                    ? global::Android.App.PendingIntentFlags.CancelCurrent | global::Android.App.PendingIntentFlags.Immutable
                    : global::Android.App.PendingIntentFlags.CancelCurrent;

                var pending = global::Android.App.PendingIntent.GetBroadcast(ctx, 9101, intent, flags);
                var alarm = (global::Android.App.AlarmManager)ctx.GetSystemService(global::Android.Content.Context.AlarmService);

                var epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                long at = (long)(sat.ToUniversalTime() - epoch).TotalMilliseconds;

                try { alarm.SetExactAndAllowWhileIdle(global::Android.App.AlarmType.RtcWakeup, at, pending); }
                catch { alarm.Set(global::Android.App.AlarmType.RtcWakeup, at, pending); }
            }
            catch { }
#endif
        }
    }
}