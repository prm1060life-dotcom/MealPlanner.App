using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public class HabitsPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;

        private readonly Label _weightTitle = new Label { FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text };
        private readonly Label _weightSub = new Label { FontSize = 12, TextColor = ThemeHelper.TextMuted };
        private readonly VerticalStackLayout _weightList = new VerticalStackLayout { Spacing = 2 };
        private readonly Entry _weightEntry = new Entry { Keyboard = Keyboard.Numeric, Placeholder = "Новый вес, кг", FontSize = 15 };

        private readonly Label _waterTitle = new Label { FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text };
        private readonly Label _waterSub = new Label { FontSize = 12, TextColor = ThemeHelper.TextMuted };
        private readonly ProgressBar _waterBar = new ProgressBar { ProgressColor = ThemeHelper.Primary };

        public HabitsPage(ProfileStorage storage)
        {
            _storage = storage;

            var top = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
            var burger = new Button { Text = "☰", FontSize = 20, BackgroundColor = Colors.Transparent, TextColor = ThemeHelper.Text };
            burger.Clicked += (s, e) => RootPage.ShowMenu();
            var title = new Label { Text = "Вес и вода", FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text, VerticalOptions = LayoutOptions.Center };
            Grid.SetColumn(title, 1);
            top.Children.Add(burger);
            top.Children.Add(title);

            var root = new VerticalStackLayout { Padding = new Thickness(14), Spacing = 12 };
            root.Children.Add(top);
            root.Children.Add(BuildWeightCard());
            root.Children.Add(BuildWaterCard());

            Content = new ScrollView { Content = root };
        }

        private Border Card(View content)
        {
            return new Border
            {
                BackgroundColor = ThemeHelper.SurfaceAlt,
                StrokeThickness = 0,
                Padding = new Thickness(14, 12),
                StrokeShape = new RoundRectangle { CornerRadius = 14 },
                Content = content
            };
        }

        private View BuildWeightCard()
        {
            var v = new VerticalStackLayout { Spacing = 8 };
            v.Children.Add(new Label { Text = "⚖️ Вес", FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text });
            v.Children.Add(_weightTitle);
            v.Children.Add(_weightSub);
            v.Children.Add(_weightList);

            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 8 };
            row.Children.Add(_weightEntry);
            var save = new Button { Text = "Записать", BackgroundColor = ThemeHelper.Primary, TextColor = Colors.White, CornerRadius = 10 };
            save.Clicked += OnSaveWeightClicked;
            Grid.SetColumn(save, 1);
            row.Children.Add(save);
            v.Children.Add(row);

            return Card(v);
        }

        private View BuildWaterCard()
        {
            var v = new VerticalStackLayout { Spacing = 8 };
            v.Children.Add(new Label { Text = "💧 Вода за сегодня", FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text });
            v.Children.Add(_waterTitle);
            v.Children.Add(_waterBar);
            v.Children.Add(_waterSub);

            var row = new HorizontalStackLayout { Spacing = 8 };
            var minus = new Button { Text = "−250", FontSize = 14, Padding = new Thickness(14, 6), BackgroundColor = ThemeHelper.Surface, TextColor = ThemeHelper.Text, CornerRadius = 10 };
            minus.Clicked += (s, e) => OnWaterClicked(-250);
            var plus = new Button { Text = "+250", FontSize = 14, Padding = new Thickness(14, 6), BackgroundColor = ThemeHelper.Primary, TextColor = Colors.White, CornerRadius = 10 };
            plus.Clicked += (s, e) => OnWaterClicked(250);
            var plus500 = new Button { Text = "+500", FontSize = 14, Padding = new Thickness(14, 6), BackgroundColor = ThemeHelper.Primary, TextColor = Colors.White, CornerRadius = 10 };
            plus500.Clicked += (s, e) => OnWaterClicked(500);
            row.Children.Add(minus);
            row.Children.Add(plus);
            row.Children.Add(plus500);
            v.Children.Add(row);

            return Card(v);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            AndroidThemeFix.ApplyToAll(this);
            await RefreshAsync();
        }

        private async Task RefreshAsync()
        {
            _profile = await _storage.LoadProfileAsync();
            if (_profile == null || _profile.Age <= 0)
            {
                _weightTitle.Text = "Заполни профиль";
                _weightSub.Text = "Меню ☰ → Мой профиль";
                _waterTitle.Text = "";
                return;
            }
            _profile.EnsureFamily();
            Render();
        }

        private void Render()
        {
            double bmi = HabitsHelper.Bmi(_profile);
            _weightTitle.Text = _profile.WeightKg.ToString("0.#") + " кг · ИМТ " + bmi.ToString("0.#");
            string delta = HabitsHelper.WeightDeltaText(_profile);
            _weightSub.Text = HabitsHelper.BmiText(bmi) +
                (delta.Length > 0 ? " · " + delta : "") +
                " · записей: " + _profile.WeightLog.Count;

            _weightList.Children.Clear();
            var last = _profile.WeightLog.OrderByDescending(w => w.Date).Take(7).ToList();
            foreach (var w in last)
            {
                _weightList.Children.Add(new Label
                {
                    Text = w.Date.ToString("dd.MM.yyyy") + "  —  " + w.Kg.ToString("0.#") + " кг",
                    FontSize = 13,
                    TextColor = ThemeHelper.TextMuted
                });
            }

            double ml = HabitsHelper.WaterToday(_profile);
            int goal = HabitsHelper.WaterGoalMl(_profile);
            _waterTitle.Text = ml.ToString("0") + " мл из " + goal + " мл";
            _waterBar.Progress = goal > 0 ? Math.Min(1.0, ml / goal) : 0;
            int glasses = (int)Math.Round(ml / 250.0);
            _waterSub.Text = "Это " + glasses + " стакан(ов) по 250 мл. Норма считается как 30 мл на кг веса.";
        }

        private async void OnSaveWeightClicked(object sender, EventArgs e)
        {
            try
            {
                string t = (_weightEntry.Text ?? "").Trim().Replace(',', '.');
                double kg;
                if (!double.TryParse(t, NumberStyles.Any, CultureInfo.InvariantCulture, out kg) || kg < 20 || kg > 300)
                {
                    await DisplayAlert("Проверь значение", "Введи вес в кг, например 78,5", "Ок");
                    return;
                }
                HabitsHelper.AddWeight(_profile, kg);
                await _storage.SaveProfileAsync(_profile);
                _weightEntry.Text = "";
                Render();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "Ок");
            }
        }

        private async void OnWaterClicked(double ml)
        {
            try
            {
                HabitsHelper.AddWater(_profile, ml);
                await _storage.SaveProfileAsync(_profile);
                Render();
            }
            catch { }
        }
    }
}