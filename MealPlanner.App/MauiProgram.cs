using Microsoft.Extensions.DependencyInjection;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;

namespace MealPlanner.App
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder.UseMauiApp<App>().ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

            try
            {
                SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_e_sqlite3());
            }
            catch { }

            AndroidThemeFix.Install();

            builder.Services.AddSingleton<ISecureVault, MauiSecureVault>();
            builder.Services.AddSingleton<ProfileStorage>();

            // Регистрация EdostavkaApiClient для работы с локальной БД цен
            string pricesDbPath = System.IO.Path.Combine(
                Microsoft.Maui.Storage.FileSystem.AppDataDirectory, "prices.db");
            builder.Services.AddSingleton(new EdostavkaApiClient(pricesDbPath));

            builder.Services.AddTransient<ConsentPage>();
            builder.Services.AddTransient<OnboardingPage>();
            builder.Services.AddTransient<RootPage>();
            builder.Services.AddTransient<FlyoutMenuPage>();
            builder.Services.AddTransient<MainPage>();
            builder.Services.AddTransient<ProfilePage>();
            builder.Services.AddTransient<PantryPage>();
            builder.Services.AddTransient<MenuPage>();
            builder.Services.AddTransient<ShoppingListPage>();
            builder.Services.AddTransient<RemindersPage>();
            builder.Services.AddTransient<FamilyPage>();
            builder.Services.AddTransient<TasteSurveyPage>();
            builder.Services.AddTransient<TemplatesPage>();
            builder.Services.AddTransient<WeekPlanningPage>();
            builder.Services.AddTransient<SupportPage>();

            return builder.Build();
        }
    }
}