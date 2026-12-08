using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace MealPlanner.App
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true,
              LaunchMode = LaunchMode.SingleTop,
              ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation |
                                     ConfigChanges.UiMode | ConfigChanges.ScreenLayout |
                                     ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        public static bool OpenPantryRequested;

        protected override void OnCreate(Bundle savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            CheckIntent(Intent);
        }

        protected override void OnNewIntent(Intent intent)
        {
            base.OnNewIntent(intent);
            Intent = intent;
            CheckIntent(intent);
        }

        private void CheckIntent(Intent intent)
        {
            if (intent == null || intent.Extras == null) return;
            if (intent.GetBooleanExtra(Platforms.Android.NotificationService.ExtraOpenPantry, false))
                OpenPantryRequested = true;
        }
    }
}