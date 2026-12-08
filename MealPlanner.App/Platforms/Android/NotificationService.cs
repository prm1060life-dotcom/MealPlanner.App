using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;

namespace MealPlanner.App.Platforms.Android
{
    public static class NotificationService
    {
        public const string ChannelId = "mealplanner_reminders";
        public const string ChannelName = "Напоминания MealPlanner";
        public const string ExtraTitle = "mp_title";
        public const string ExtraMessage = "mp_message";
        public const string ExtraOpenPantry = "mp_open_pantry";
        public const int DailyRequestCode = 9001;

        private static bool _channelCreated;

        public static void EnsureChannel()
        {
            if (_channelCreated) return;
            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            {
                var channel = new NotificationChannel(
                    ChannelId,
                    new Java.Lang.String(ChannelName),
                    NotificationImportance.Default)
                {
                    Description = "Ежедневные напоминания обновить список продуктов"
                };
                channel.EnableVibration(true);
                var manager = (NotificationManager)global::Android.App.Application.Context
                    .GetSystemService(Context.NotificationService);
                manager.CreateNotificationChannel(channel);
            }
            _channelCreated = true;
        }

        public static void Show(string title, string message, bool openPantry)
        {
            EnsureChannel();
            var ctx = global::Android.App.Application.Context;

            var intent = new Intent(ctx, typeof(MainActivity));
            intent.PutExtra(ExtraOpenPantry, openPantry);
            intent.PutExtra(ExtraTitle, title);
            intent.PutExtra(ExtraMessage, message);
            intent.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);

            var flags = Build.VERSION.SdkInt >= BuildVersionCodes.S
                ? PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable
                : PendingIntentFlags.UpdateCurrent;

            var pending = PendingIntent.GetActivity(ctx, 100, intent, flags);

            var builder = new NotificationCompat.Builder(ctx, ChannelId)
                .SetContentIntent(pending)
                .SetContentTitle(title)
                .SetContentText(message)
                .SetStyle(new NotificationCompat.BigTextStyle().BigText(message))
                .SetSmallIcon(global::Android.Resource.Drawable.IcDialogInfo)
                .SetAutoCancel(true)
                .SetPriority((int)NotificationPriority.Default);

            var manager = NotificationManagerCompat.From(ctx);
            try { manager.Notify(1, builder.Build()); }
            catch { }
        }

        public static void ScheduleDaily(int hour, int minute, string title, string message)
        {
            EnsureChannel();
            var ctx = global::Android.App.Application.Context;

            var intent = new Intent(ctx, typeof(ReminderReceiver));
            intent.PutExtra(ExtraTitle, title);
            intent.PutExtra(ExtraMessage, message);
            intent.PutExtra("hour", hour);
            intent.PutExtra("minute", minute);

            var flags = Build.VERSION.SdkInt >= BuildVersionCodes.S
                ? PendingIntentFlags.CancelCurrent | PendingIntentFlags.Immutable
                : PendingIntentFlags.CancelCurrent;

            var pending = PendingIntent.GetBroadcast(ctx, DailyRequestCode, intent, flags);
            var alarm = (AlarmManager)ctx.GetSystemService(Context.AlarmService);
            long triggerAt = NextTriggerMillis(hour, minute);

            try
            {
                if (Build.VERSION.SdkInt >= BuildVersionCodes.M)
                    alarm.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, triggerAt, pending);
                else
                    alarm.SetExact(AlarmType.RtcWakeup, triggerAt, pending);
            }
            catch
            {
                try { alarm.Set(AlarmType.RtcWakeup, triggerAt, pending); } catch { }
            }
        }

        public static void CancelDaily()
        {
            try
            {
                var ctx = global::Android.App.Application.Context;
                var intent = new Intent(ctx, typeof(ReminderReceiver));
                var flags = Build.VERSION.SdkInt >= BuildVersionCodes.S
                    ? PendingIntentFlags.CancelCurrent | PendingIntentFlags.Immutable
                    : PendingIntentFlags.CancelCurrent;
                var pending = PendingIntent.GetBroadcast(ctx, DailyRequestCode, intent, flags);
                var alarm = (AlarmManager)ctx.GetSystemService(Context.AlarmService);
                alarm.Cancel(pending);
            }
            catch { }
        }

        public static long NextTriggerMillis(int hour, int minute)
        {
            var now = System.DateTime.Now;
            var target = new System.DateTime(now.Year, now.Month, now.Day, hour, minute, 0);
            if (target <= now) target = target.AddDays(1);
            var epoch = new System.DateTime(1970, 1, 1, 0, 0, 0, System.DateTimeKind.Utc);
            return (long)(target.ToUniversalTime() - epoch).TotalMilliseconds;
        }
    }
}