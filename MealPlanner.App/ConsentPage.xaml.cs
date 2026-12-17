using MealPlanner.App.Services;
using MealPlanner.Core;
using System;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;
using System.Net.Mime;

namespace MealPlanner.App
{
    public partial class ConsentPage : ContentPage
    {
        private readonly ProfileStorage _storage;

        public ConsentPage(ProfileStorage storage)
        {
            InitializeComponent();
            _storage = storage;
        }

        private async void OnAcceptClicked(object sender, EventArgs e)
        {
            try
            {
                Preferences.Default.Set("consent_given", true);
                Preferences.Default.Set("consent_date", DateTime.Now.ToString("o"));

                // Даём UI отрисовать нажатие кнопки
                await Task.Delay(50);

                await AfterConsentAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", AppTexts.HumanError(ex), "OK");
            }
        }

        private async Task AfterConsentAsync()
        {
            string choice = await DisplayActionSheet(
                "У тебя уже есть копия данных MealPlanner?",
                "Отмена", null,
                "📥 Импортировать резервную копию",
                "🆕 Создать новый профиль");

            if (choice != null && choice.Contains("Импортировать"))
            {
                bool ok = await BackupFlow.ImportWithUiAsync(this, _storage);
                if (ok)
                {
                    Preferences.Default.Set("onboarding_done", true);
                    Microsoft.Maui.Controls.Application.Current.MainPage = new RootPage(_storage);
                    return;
                }
            }

            Microsoft.Maui.Controls.Application.Current.MainPage = new NavigationPage(new OnboardingPage(_storage));
        }

        private async void OnDeclineClicked(object sender, EventArgs e)
        {
            bool confirm = await DisplayAlert("Отказаться?",
                "Без согласия на обработку данных приложение не может работать — " +
                "профиль хранится локально в зашифрованном виде.",
                "Выйти", "Назад");
            if (!confirm) return;

#if ANDROID
            Java.Lang.JavaSystem.Exit(0);
#else
            Application.Current.Quit();
#endif
        }
    }
}