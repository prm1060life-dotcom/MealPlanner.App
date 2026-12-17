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
        private readonly HorizontalStackLayout _weightChart = new HorizontalStackLayout { Spacing = 5, Padding = new Thickness(0, 6) };
        private readonly Label _weightChartHint = new Label { FontSize = 11, TextColor = ThemeHelper.TextMuted };

        private readonly Label _waterTitle = new Label { FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text };
        private readonly Label _waterSub = new Label { FontSize = 12, TextColor = ThemeHelper.TextMuted };
        private readonly ProgressBar _waterBar = new ProgressBar { ProgressColor = ThemeHelper.Primary };
        private readonly HorizontalStackLayout _waterWeek = new HorizontalStackLayout { Spacing = 6, Padding = new Thickness(0, 6) };

        private static readonly string[] DayShort = { "Вс", "Пн", "Вт", "Ср", "Чт", "Пт", "Сб" };

        public HabitsPage(ProfileStorage storage)
        {
            _storage = storage;
            Title = "Вес и вода";

            var root = new VerticalStackLayout { Padding = new Thickness(14), Spacing = 12 };
            root.Children.Add(BuildWeightCard());
            root.Children.Add(BuildWeightChartCard());
            root.Children.Add(BuildWaterCard());
            root.Children.Add(BuildWaterWeekCard());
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

        private View BuildWeightChartCard()
        {
            var v = new VerticalStackLayout { Spacing = 4 };
            v.Children.Add(new Label { Text = "📈 Динамика веса", FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text });
            v.Children.Add(new ScrollView { Orientation = ScrollOrientation.Horizontal, Content = _weightChart });
            v.Children.Add(_weightChartHint);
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
            row.Children.Add(minus); row.Children.Add(plus); row.Children.Add(plus500);
            v.Children.Add(row);
            return Card(v);
        }

        private View BuildWaterWeekCard()
        {
            var v = new VerticalStackLayout { Spacing = 4 };
            v.Children.Add(new Label { Text = "🗓️ Вода за неделю", FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text });
            v.Children.Add(_waterWeek);
            v.Children.Add(new Label { Text = "Зелёный столбик — норма выполнена.", FontSize = 11, TextColor = ThemeHelper.TextMuted });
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

        private double WaterOn(DateTime d)
        {
            if (_profile.WaterLog == null) return 0;
            var x = _profile.WaterLog.FirstOrDefault(w => w.Date.Date == d.Date);
            return x != null ? x.Ml : 0;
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
            foreach (var w in _profile.WeightLog.OrderByDescending(x => x.Date).Take(5))
                _weightList.Children.Add(new Label { Text = w.Date.ToString("dd.MM.yyyy") + "  —  " + w.Kg.ToString("0.#") + " кг", FontSize = 13, TextColor = ThemeHelper.TextMuted });

            RenderWeightChart();
            RenderWaterWeek();

            double ml = HabitsHelper.WaterToday(_profile);
            int goal = HabitsHelper.WaterGoalMl(_profile);
            _waterTitle.Text = ml.ToString("0") + " мл из " + goal + " мл";
            _waterBar.Progress = goal > 0 ? Math.Min(1.0, ml / goal) : 0;
            _waterSub.Text = "Это " + (int)Math.Round(ml / 250.0) + " стакан(ов) по 250 мл. Норма — 30 мл на кг веса.";
        }

        private void RenderWeightChart()
        {
            _weightChart.Children.Clear();
            var data = _profile.WeightLog.OrderBy(x => x.Date).TakeLast(14).ToList();
            if (data.Count < 2)
            {
                _weightChartHint.Text = "Добавь минимум 2 записи веса, чтобы увидеть график.";
                return;
            }
            double min = data.Min(x => x.Kg), max = data.Max(x => x.Kg);
            double span = Math.Max(0.5, max - min);
            _weightChartHint.Text = "Мин " + min.ToString("0.#") + " · Макс " + max.ToString("0.#") + " кг · последние " + data.Count + " записей";

            for (int i = 0; i < data.Count; i++)
            {
                var w = data[i];
                double h = 18 + 92 * (w.Kg - min) / span;
                bool down = i > 0 && w.Kg <= data[i - 1].Kg;
                var bar = new BoxView
                {
                    WidthRequest = 16,
                    HeightRequest = h,
                    CornerRadius = new CornerRadius(4),
                    Color = down ? ThemeHelper.Primary : Color.FromArgb("#E8A23D"),
                    VerticalOptions = LayoutOptions.End
                };
                var col = new VerticalStackLayout { Spacing = 3, WidthRequest = 20 };
                var holder = new Grid { HeightRequest = 112 };
                holder.Children.Add(bar);
                col.Children.Add(holder);
                col.Children.Add(new Label { Text = w.Date.ToString("dd.MM"), FontSize = 8, TextColor = ThemeHelper.TextMuted, HorizontalTextAlignment = TextAlignment.Center });
                _weightChart.Children.Add(col);
            }
        }

        private void RenderWaterWeek()
        {
            _waterWeek.Children.Clear();
            int goal = HabitsHelper.WaterGoalMl(_profile);
            for (int i = 6; i >= 0; i--)
            {
                var d = DateTime.Today.AddDays(-i);
                double ml = WaterOn(d);
                double frac = goal > 0 ? Math.Min(1.0, ml / goal) : 0;
                bool done = ml >= goal && goal > 0;
                var bar = new BoxView
                {
                    WidthRequest = 22,
                    HeightRequest = 10 + 90 * frac,
                    CornerRadius = new CornerRadius(5),
                    Color = done ? ThemeHelper.Primary : ThemeHelper.Surface,
                    VerticalOptions = LayoutOptions.End
                };
                var holder = new Grid { HeightRequest = 104 };
                holder.Children.Add(bar);
                var col = new VerticalStackLayout { Spacing = 3, WidthRequest = 30 };
                col.Children.Add(holder);
                col.Children.Add(new Label { Text = DayShort[(int)d.DayOfWeek], FontSize = 10, TextColor = ThemeHelper.TextMuted, HorizontalTextAlignment = TextAlignment.Center });
                _waterWeek.Children.Add(col);
            }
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
            catch (Exception ex) { await DisplayAlert("Ошибка", ex.Message, "Ок"); }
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