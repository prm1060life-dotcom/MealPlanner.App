using System;
using MealPlanner.App.Services;
using MealPlanner.Core;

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

        private void OnAcceptClicked(object sender, EventArgs e)
        {
            try
            {
                Preferences.Default.Set("consent_given", true);
                Preferences.Default.Set("consent_date", DateTime.Now.ToString("o"));

                // СРАЗУ онбординг
                Application.Current.MainPage = new NavigationPage(new OnboardingPage(_storage));
            }
            catch (Exception ex)
            {
                DisplayAlert("Ошибка", AppTexts.HumanError(ex), "OK");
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