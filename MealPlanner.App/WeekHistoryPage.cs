using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public class WeekHistoryPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;
        private readonly VerticalStackLayout _panel = new VerticalStackLayout { Spacing = 8 };
        private readonly Label _status = new Label { FontSize = 12, TextColor = ThemeHelper.TextMuted };

        public WeekHistoryPage(ProfileStorage storage)
        {
            _storage = storage;
            Title = "История недель";

            var top = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
            var burger = new Button { Text = "☰", FontSize = 20, BackgroundColor = Colors.Transparent, TextColor = ThemeHelper.Text };
            burger.Clicked += (s, e) => RootPage.ShowMenu();
            var title = new Label { Text = "История недель", FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text, VerticalOptions = LayoutOptions.Center };
            Grid.SetColumn(title, 1);
            top.Children.Add(burger);
            top.Children.Add(title);

            var root = new VerticalStackLayout { Padding = new Thickness(14), Spacing = 10 };
            root.Children.Add(top);
            root.Children.Add(new Label { Text = "Хранятся последние 12 недель. Повтори удачное меню на любую неделю.", FontSize = 12, TextColor = ThemeHelper.TextMuted });
            root.Children.Add(_status);
            root.Children.Add(_panel);
            Content = new ScrollView { Content = root };
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            AndroidThemeFix.ApplyToAll(this);
            await LoadWeeksAsync();
        }

        private async Task LoadWeeksAsync()
        {
            _panel.Children.Clear();
            _profile = await _storage.LoadProfileAsync();
            if (_profile == null) { _status.Text = "Профиль не заполнен"; return; }
            _profile.EnsureFamily();

            var weeks = _profile.PlannedWeeks.OrderByDescending(w => w.WeekStart).ToList();
            if (weeks.Count == 0)
            {
                _status.Text = "Пока пусто. Составь план в «Планировании недели» — он появится здесь.";
                return;
            }
            _status.Text = "Недель в истории: " + weeks.Count;

            foreach (var w in weeks)
            {
                var week = w;
                var card = new Border
                {
                    BackgroundColor = ThemeHelper.SurfaceAlt,
                    StrokeThickness = 0,
                    Padding = new Thickness(14, 12),
                    StrokeShape = new RoundRectangle { CornerRadius = 14 }
                };
                var v = new VerticalStackLayout { Spacing = 4 };
                v.Children.Add(new Label { Text = week.RangeText, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text });
                v.Children.Add(new Label { Text = week.StatusText, FontSize = 12, TextColor = ThemeHelper.TextMuted });

                int dishes = 0;
                if (week.Structure != null)
                    foreach (var day in week.Structure)
                        foreach (var meal in day)
                            dishes += meal.Count;
                v.Children.Add(new Label { Text = "Блюд: " + dishes + " · создано " + week.CreatedAt.ToString("dd.MM.yyyy"), FontSize = 11, TextColor = ThemeHelper.TextMuted });

                var row = new HorizontalStackLayout { Spacing = 8 };
                var repeat = new Button { Text = "🔁 Повторить", FontSize = 13, Padding = new Thickness(12, 4), BackgroundColor = ThemeHelper.Primary, TextColor = Colors.White, CornerRadius = 10 };
                repeat.Clicked += async (s, e) => await RepeatAsync(week);
                var del = new Button { Text = "🗑", FontSize = 13, Padding = new Thickness(12, 4), BackgroundColor = Colors.Transparent, TextColor = ThemeHelper.TextMuted };
                del.Clicked += async (s, e) => await DeleteAsync(week);
                row.Children.Add(repeat);
                row.Children.Add(del);
                v.Children.Add(row);

                card.Content = v;
                _panel.Children.Add(card);
            }
        }

        private async Task RepeatAsync(PlannedWeek week)
        {
            var starts = WeekHelper.AvailableWeekStarts();
            var labels = starts.Select(WeekHelper.WeekLabel).ToArray();
            string choice = await DisplayActionSheet("На какую неделю повторить?", "Отмена", null, labels);
            if (choice == null || choice == "Отмена") return;
            int idx = Array.IndexOf(labels, choice);
            if (idx < 0) return;

            var clone = Clone(week, starts[idx]);
            var existing = WeekHelper.FindByStart(_profile.PlannedWeeks, starts[idx]);
            if (existing != null)
            {
                bool ok = await DisplayAlert("Заменить план?",
                    "На этой неделе уже есть план. Заменить его повтором?", "Заменить", "Отмена");
                if (!ok) return;
                _profile.PlannedWeeks.Remove(existing);
            }
            _profile.PlannedWeeks.Add(clone);
            _profile.TodayMenuJson = null;
            _profile.TodayMenuDate = null;
            await _storage.SaveProfileAsync(_profile);
            await LoadWeeksAsync();

            bool open = await DisplayAlert("Готово ✅",
                "Меню «" + week.RangeText + "» повторено на " + clone.RangeText +
                ".\nОткрой «Меню» — блюда подставятся автоматически.", "Открыть меню", "Позже");
            if (open) RootPage.Go("menu");
        }

        private async Task DeleteAsync(PlannedWeek week)
        {
            bool ok = await DisplayAlert("Удалить неделю?", week.RangeText, "Удалить", "Отмена");
            if (!ok) return;
            _profile.PlannedWeeks.Remove(week);
            await _storage.SaveProfileAsync(_profile);
            await LoadWeeksAsync();
        }

        private static PlannedWeek Clone(PlannedWeek src, DateTime newStart)
        {
            var c = new PlannedWeek
            {
                WeekStart = newStart.Date,
                IsAutoGenerated = false,
                ShoppingDone = false,
                CreatedAt = DateTime.Now
            };
            if (src.Structure != null)
                foreach (var day in src.Structure)
                {
                    var d = new List<List<int>>();
                    foreach (var meal in day) d.Add(new List<int>(meal));
                    c.Structure.Add(d);
                }
            if (src.Portions != null)
                foreach (var day in src.Portions)
                {
                    var d = new List<List<double>>();
                    foreach (var meal in day) d.Add(new List<double>(meal));
                    c.Portions.Add(d);
                }
            return c;
        }
    }
}