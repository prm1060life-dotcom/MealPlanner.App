using Android.App;
using Android.Content.PM;
using Microsoft.Maui;

namespace MealPlanner.App
{
    [Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true,
        ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation |
                              ConfigChanges.UiMode | ConfigChanges.ScreenLayout |
                              ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        // Флаг для открытия кладовки из уведомления
        public static bool OpenPantryRequested { get; set; }
    }
}