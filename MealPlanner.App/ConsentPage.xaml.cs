using System;
using MealPlanner.App.Services;
using MealPlanner.Core;
using System.Threading.Tasks;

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

                Application.Current.MainPage = new NavigationPage(new OnboardingPage(_storage));
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", AppTexts.HumanError(ex), "OK");
            }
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