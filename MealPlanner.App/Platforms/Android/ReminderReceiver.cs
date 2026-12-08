using Android.App;
using Android.Content;

namespace MealPlanner.App.Platforms.Android
{
    [BroadcastReceiver(Enabled = true, Exported = false, Label = "MealPlanner Reminder")]
    public class ReminderReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context context, Intent intent)
        {
            if (intent == null) return;

            string title = intent.GetStringExtra(NotificationService.ExtraTitle)
                           ?? "Обновите продукты 🏠";
            string message = intent.GetStringExtra(NotificationService.ExtraMessage)
                             ?? "Отметьте, что есть дома — меню подстроится под ваши продукты";

            NotificationService.Show(title, message, true);

            int hour = intent.GetIntExtra("hour", 20);
            int minute = intent.GetIntExtra("minute", 0);
            NotificationService.ScheduleDaily(hour, minute, title, message);
        }
    }
}