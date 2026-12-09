using System;
using System.Threading.Tasks;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;

namespace MealPlanner.App
{
    public partial class App : Application
    {
        private readonly ProfileStorage _storage;

        public static bool RecipesReady { get; private set; }
        public static Task WarmupTask { get; private set; }

        public App(ProfileStorage storage)
        {
            InitializeComponent();
            Diag.Reset();
            Diag.Log("App ctor");
            _storage = storage;
            ThemeHelper.SetTheme(ThemeHelper.GetSavedTheme());

            AppDomain.CurrentDomain.UnhandledException += OnUnhandled;
            TaskScheduler.UnobservedTaskException += OnUnobservedTask;

            // ПРОГРЕВ БАЗЫ В ФОНЕ — без Init, просто Warmup
            WarmupTask = Task.Run(() =>
            {
                try
                {
                    RecipeDatabase.Warmup();
                    RecipesReady = true;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Warmup failed: " + ex.Message);
                }
            });
        }

        protected override Window CreateWindow(IActivationState activationState)
        {
            bool consent = Preferences.Default.Get("consent_given", false);
            bool onboarded = Preferences.Default.Get("onboarding_done", false);

            Page startPage;
            if (!consent)
                startPage = new NavigationPage(new ConsentPage(_storage));
            else if (!onboarded)
                startPage = new NavigationPage(new OnboardingPage(_storage));
            else
                startPage = new RootPage(_storage);

            var window = new Window(startPage);
            VerifyProfileAsync();
            return window;
        }

        private async void VerifyProfileAsync()
        {
            try
            {
                if (!Preferences.Default.Get("consent_given", false)) return;
                if (!Preferences.Default.Get("onboarding_done", false)) return;

                var profile = await _storage.LoadProfileAsync();
                if (profile != null && profile.Age > 0) return;

                var nav = MainPage as NavigationPage;
                if (nav != null && (nav.CurrentPage is ConsentPage || nav.CurrentPage is OnboardingPage))
                    return;

                if (MainPage is RootPage)
                    MainPage = new NavigationPage(new OnboardingPage(_storage));
            }
            catch (Exception ex) { Diag.Log("VerifyProfile: " + ex.Message); }
        }

        public static async Task EnsureRecipesAsync()
        {
            if (RecipesReady) return;
            if (WarmupTask != null)
            {
                try { await WarmupTask; } catch { }
            }
            if (!RecipesReady)
            {
                await Task.Run(() =>
                {
                    try { RecipeDatabase.Warmup(); RecipesReady = true; } catch { }
                });
            }
        }

        private void OnUnhandled(object sender, UnhandledExceptionEventArgs e)
        {
            var ex = e.ExceptionObject as Exception;
            System.Diagnostics.Debug.WriteLine("FATAL: " + (ex != null ? ex.ToString() : "unknown"));
            try
            {
                string path = System.IO.Path.Combine(FileSystem.AppDataDirectory, "crash.log");
                System.IO.File.AppendAllText(path,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\n" +
                    (ex != null ? ex.ToString() : "unknown") + "\n\n");
            }
            catch { }
        }

        private void OnUnobservedTask(object sender, UnobservedTaskExceptionEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine("TASK ERROR: " + e.Exception.Message);
            e.SetObserved();
        }
    }
}