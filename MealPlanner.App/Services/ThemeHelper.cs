using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using MealPlanner.Core;

namespace MealPlanner.App.Services
{
    public static class ThemeHelper
    {
        public static bool IsDark
        {
            get
            {
                var app = Application.Current;
                if (app == null) return false;
                var user = app.UserAppTheme;
                if (user == AppTheme.Dark) return true;
                if (user == AppTheme.Light) return false;
                if (app.PlatformAppTheme == AppTheme.Dark) return true;
                return app.RequestedTheme == AppTheme.Dark;
            }
        }

        public static Color C(string lightHex, string darkHex)
        {
            return Color.FromArgb(IsDark ? darkHex : lightHex);
        }

        public static Color Text { get { return C(ThemeColors.TextLight, ThemeColors.TextDark); } }
        public static Color TextMuted { get { return C(ThemeColors.TextMutedLight, ThemeColors.TextMutedDark); } }
        public static Color Surface { get { return C(ThemeColors.SurfaceLight, ThemeColors.SurfaceDark); } }
        public static Color SurfaceAlt { get { return C(ThemeColors.SurfaceAltLight, ThemeColors.SurfaceAltDark); } }
        public static Color FieldBg { get { return C(ThemeColors.FieldBgLight, ThemeColors.FieldBgDark); } }
        public static Color Border { get { return C(ThemeColors.BorderLight, ThemeColors.BorderDark); } }
        public static Color Primary { get { return C(ThemeColors.PrimaryLight, ThemeColors.PrimaryDark); } }
        public static Color Danger { get { return C(ThemeColors.DangerLight, ThemeColors.DangerDark); } }
        public static Color Warning { get { return C(ThemeColors.WarningLight, ThemeColors.WarningDark); } }

        public static void SetTheme(int mode)
        {
            Preferences.Default.Set("app_theme", mode);
            Application.Current.UserAppTheme =
                mode == 1 ? AppTheme.Light :
                (mode == 2 ? AppTheme.Dark : AppTheme.Unspecified);

            // перекрасить нативные поля на всех открытых страницах
            var nav = Application.Current.MainPage as NavigationPage;
            if (nav != null)
                foreach (var p in nav.Navigation.NavigationStack)
                    AndroidThemeFix.ApplyToAll(p);
            else
                AndroidThemeFix.ApplyToAll(Application.Current.MainPage as Page);
        }

        public static int GetSavedTheme()
        {
            return Preferences.Default.Get("app_theme", 0);
        }
    }
}