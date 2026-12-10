using System;
using System.Threading.Tasks;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;
using Microsoft.Maui.Storage;

namespace MealPlanner.App
{
    public partial class App : Application
    {
        private readonly ProfileStorage _storage;

        public static bool RecipesReady { get; private set; }
        public static Task WarmupTask { get; private set; }

        private const int DbVersion = 1;   // увеличивай при обновлении recipes.db

        public App(ProfileStorage storage)
        {
            InitializeComponent();
            _storage = storage;
            ThemeHelper.SetTheme(ThemeHelper.GetSavedTheme());

            AppDomain.CurrentDomain.UnhandledException += OnUnhandled;
            TaskScheduler.UnobservedTaskException += OnUnobservedTask;

            WarmupTask = Task.Run(async () =>
            {
                try
                {
                    string dbPath = System.IO.Path.Combine(
                        FileSystem.AppDataDirectory, "recipes.db");

                    int saved = Preferences.Default.Get("recipes_db_version", 0);
                    if (saved < DbVersion && System.IO.File.Exists(dbPath))
                        System.IO.File.Delete(dbPath);

                    if (!System.IO.File.Exists(dbPath))
                    {
                        using (var src = await FileSystem.OpenAppPackageFileAsync("recipes.db"))
                        using (var dst = System.IO.File.Create(dbPath))
                            await src.CopyToAsync(dst);
                        Preferences.Default.Set("recipes_db_version", DbVersion);
                    }

                    RecipeDatabase.Init(dbPath);
                    RecipeDatabase.Warmup();
                    RecipesReady = true;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("DB init failed: " + ex);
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

            return new Window(startPage);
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