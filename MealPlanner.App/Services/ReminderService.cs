using System.Threading.Tasks;

namespace MealPlanner.App.Services
{
    public static class ReminderService
    {
        private const string Title = "Обновите продукты 🏠";
        private const string Message = "Отметьте, что есть дома — меню подстроится под ваши продукты";

        public static async Task<bool> RequestPermissionAsync()
        {
#if ANDROID
            try
            {
                var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
                if (status == PermissionStatus.Granted) return true;
                status = await Permissions.RequestAsync<Permissions.PostNotifications>();
                return status == PermissionStatus.Granted;
            }
            catch { return false; }
#else
            return await Task.FromResult(true);
#endif
        }

        public static async Task<bool> EnableAsync(int hour, int minute)
        {
            bool granted = await RequestPermissionAsync();
            if (!granted) return false;

            Preferences.Default.Set("reminder_enabled", true);
            Preferences.Default.Set("reminder_hour", hour);
            Preferences.Default.Set("reminder_minute", minute);

#if ANDROID
            Platforms.Android.NotificationService.ScheduleDaily(hour, minute, Title, Message);
#endif
            return true;
        }

        public static void Disable()
        {
            Preferences.Default.Set("reminder_enabled", false);
#if ANDROID
            Platforms.Android.NotificationService.CancelDaily();
#endif
        }

        public static void SendTest()
        {
#if ANDROID
            try
            {
                var ctx = global::Android.App.Application.Context;
                var intent = new global::Android.Content.Intent(ctx, typeof(Platforms.Android.ReminderReceiver));
                intent.PutExtra(Platforms.Android.NotificationService.ExtraTitle, Title);
                intent.PutExtra(Platforms.Android.NotificationService.ExtraMessage, "Это тестовое напоминание ✅");
                intent.PutExtra("hour", Preferences.Default.Get("reminder_hour", 20));
                intent.PutExtra("minute", Preferences.Default.Get("reminder_minute", 0));

                var flags = global::Android.OS.Build.VERSION.SdkInt >= global::Android.OS.BuildVersionCodes.S
                    ? global::Android.App.PendingIntentFlags.CancelCurrent | global::Android.App.PendingIntentFlags.Immutable
                    : global::Android.App.PendingIntentFlags.CancelCurrent;

                var pending = global::Android.App.PendingIntent.GetBroadcast(ctx, 9099, intent, flags);
                var alarm = (global::Android.App.AlarmManager)ctx.GetSystemService(global::Android.Content.Context.AlarmService);
                long at = Java.Lang.JavaSystem.CurrentTimeMillis() + 5000;
                try { alarm.SetExact(global::Android.App.AlarmType.RtcWakeup, at, pending); }
                catch { alarm.Set(global::Android.App.AlarmType.RtcWakeup, at, pending); }
            }
            catch { }
#endif
        }
    }
}