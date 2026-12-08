using Android.App;
using Android.Content;

namespace MealPlanner.App.Platforms.Android
{
    [BroadcastReceiver(Enabled = true, Exported = true, Label = "MealPlanner Boot")]
    [IntentFilter(new[] { Intent.ActionBootCompleted })]
    public class BootReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context context, Intent intent)
        {
            if (intent == null || intent.Action != Intent.ActionBootCompleted) return;

            try
            {
                bool enabled = Microsoft.Maui.Storage.Preferences.Default.Get("reminder_enabled", false);
                if (!enabled) return;

                int hour = Microsoft.Maui.Storage.Preferences.Default.Get("reminder_hour", 20);
                int minute = Microsoft.Maui.Storage.Preferences.Default.Get("reminder_minute", 0);

                NotificationService.ScheduleDaily(hour, minute,
                    "Обновите продукты 🏠",
                    "Отметьте, что есть дома — меню подстроится под ваши продукты");
            }
            catch { }
        }
    }
}