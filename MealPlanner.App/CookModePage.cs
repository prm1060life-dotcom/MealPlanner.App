using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Devices;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public class CookModePage : ContentPage
    {
        private readonly Recipe _recipe;
        private readonly double _portions;
        private readonly UserProfile _profile;
        private int _timerSeconds;
        private int _timerRemaining;
        private bool _timerRunning;

        private readonly Label _timerLabel;
        private readonly Button _timerStartBtn;
        private readonly Label _statusLabel;
        private readonly Border _timerCard;

        public event Action<double> CookingCompleted;

        public CookModePage(Recipe recipe, double portions, UserProfile profile)
        {
            _recipe = recipe;
            _portions = portions;
            _profile = profile;
            Title = "Готовим";

            // Шапка
            var headLayout = new VerticalStackLayout { Spacing = 4 };
            headLayout.Children.Add(new Label
            {
                Text = recipe.Title,
                FontSize = 17,
                FontAttributes = FontAttributes.Bold
            });
            headLayout.Children.Add(new Label
            {
                Text = portions.ToString("0.##") + " порции · " +
                       (recipe.Calories * portions).ToString("F0") + " ккал",
                FontSize = 11,
                TextColor = ThemeHelper.TextMuted
            });
            var head = new Border
            {
                BackgroundColor = ThemeHelper.Surface,
                StrokeThickness = 0,
                Padding = new Thickness(14),
                Margin = new Thickness(12, 10, 12, 6),
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                Content = headLayout
            };

            // Ингредиенты
            var ingPanel = new VerticalStackLayout { Spacing = 6 };
            if (recipe.Ingredients != null)
            {
                foreach (var ing in recipe.Ingredients)
                {
                    if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                    double grams = ing.AmountGrams * portions;
                    bool have = profile != null && PantryHelper.Has(profile.Pantry, ing.ProductName);

                    var g = new Grid
                    {
                        ColumnDefinitions = new ColumnDefinitionCollection
                        {
                            new ColumnDefinition(new GridLength(28)),
                            new ColumnDefinition(GridLength.Star),
                            new ColumnDefinition(GridLength.Auto)
                        },
                        ColumnSpacing = 8
                    };
                    g.Children.Add(new Label
                    {
                        Text = have ? "✓" : "○",
                        FontSize = 16,
                        TextColor = have ? ThemeHelper.Primary : ThemeHelper.TextMuted,
                        VerticalOptions = LayoutOptions.Center
                    });
                    var n = new Label
                    {
                        Text = IngredientNormalizer.DisplayName(ing.ProductName),
                        FontSize = 17,
                        VerticalOptions = LayoutOptions.Center
                    };
                    Grid.SetColumn(n, 1); g.Children.Add(n);
                    var a = new Label
                    {
                        Text = grams >= 1000 ? (grams / 1000.0).ToString("0.##") + " кг" : grams.ToString("F0") + " г",
                        FontSize = 17,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = ThemeHelper.Primary,
                        VerticalOptions = LayoutOptions.Center
                    };
                    Grid.SetColumn(a, 2); g.Children.Add(a);
                    ingPanel.Children.Add(g);
                }
            }

            // Таймер
            _timerLabel = new Label
            {
                Text = "00:00",
                FontSize = 42,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center,
                TextColor = ThemeHelper.Primary
            };
            _timerStartBtn = new Button
            {
                Text = "Старт",
                WidthRequest = 110,
                HeightRequest = 42,
                BackgroundColor = ThemeHelper.Primary,
                TextColor = Colors.White
            };
            _timerStartBtn.Clicked += OnTimerStartClicked;
            var resetBtn = new Button { Text = "Сброс", WidthRequest = 90, HeightRequest = 42 };
            resetBtn.Clicked += OnTimerResetClicked;

            var timerButtons = new HorizontalStackLayout
            {
                Spacing = 8,
                HorizontalOptions = LayoutOptions.Center,
                Children = { _timerStartBtn, resetBtn }
            };
            var timerLayout = new VerticalStackLayout
            {
                Spacing = 8,
                HorizontalOptions = LayoutOptions.Center,
                Children =
                {
                    new Label { Text = "⏱ Таймер", FontSize = 14, HorizontalOptions = LayoutOptions.Center },
                    _timerLabel, timerButtons
                }
            };
            _timerCard = new Border
            {
                BackgroundColor = ThemeHelper.Surface,
                StrokeThickness = 0,
                Padding = new Thickness(14),
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                Content = timerLayout,
                IsVisible = recipe.CookTimeMinutes > 0
            };

            if (recipe.CookTimeMinutes > 0)
            {
                _timerSeconds = recipe.CookTimeMinutes * 60;
                _timerRemaining = _timerSeconds;
                UpdateTimerLabel();
            }

            string steps = !string.IsNullOrWhiteSpace(recipe.Instructions) &&
                           !recipe.Instructions.StartsWith("http")
                ? recipe.Instructions
                : "Пошаговое описание доступно по кнопке «Открыть источник» в карточке блюда.";

            var body = new VerticalStackLayout { Padding = new Thickness(16, 0), Spacing = 14 };
            body.Children.Add(new Label { Text = "Продукты", FontSize = 18, FontAttributes = FontAttributes.Bold });
            body.Children.Add(ingPanel);
            body.Children.Add(new Label { Text = "Приготовление", FontSize = 18, FontAttributes = FontAttributes.Bold });
            body.Children.Add(new Label { Text = steps, FontSize = 17, LineHeight = 1.5 });
            body.Children.Add(_timerCard);

            var scroll = new ScrollView { Content = body };

            // Низ
            _statusLabel = new Label { FontSize = 11, TextColor = ThemeHelper.TextMuted };
            var closeBtn = new Button { Text = "Закрыть", HeightRequest = 46 };
            closeBtn.Clicked += OnCloseClicked;
            var doneBtn = new Button
            {
                Text = "✓ Приготовлено",
                HeightRequest = 46,
                BackgroundColor = ThemeHelper.Primary,
                TextColor = Colors.White
            };
            doneBtn.Clicked += OnDoneClicked;

            var footerBtns = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Star)
                },
                ColumnSpacing = 8,
                Children = { closeBtn, doneBtn }
            };
            Grid.SetColumn(doneBtn, 1);

            var footer = new VerticalStackLayout
            {
                Padding = new Thickness(12, 8),
                Spacing = 6,
                BackgroundColor = ThemeHelper.Surface,
                Children = { _statusLabel, footerBtns }
            };

            var grid = new Grid
            {
                RowDefinitions = new RowDefinitionCollection
                {
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Star),
                    new RowDefinition(GridLength.Auto)
                }
            };
            grid.Children.Add(head);
            Grid.SetRow(scroll, 1); grid.Children.Add(scroll);
            Grid.SetRow(footer, 2); grid.Children.Add(footer);

            Content = grid;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            try { DeviceDisplay.Current.KeepScreenOn = true; } catch { }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            try { DeviceDisplay.Current.KeepScreenOn = false; } catch { }
            _timerRunning = false;
        }

        private void UpdateTimerLabel()
        {
            int m = _timerRemaining / 60;
            int s = _timerRemaining % 60;
            _timerLabel.Text = m.ToString("00") + ":" + s.ToString("00");
        }

        private void OnTimerStartClicked(object sender, EventArgs e)
        {
            if (_timerRunning)
            {
                _timerRunning = false;
                _timerStartBtn.Text = "Старт";
                return;
            }
            _timerRunning = true;
            _timerStartBtn.Text = "Пауза";

            Device.StartTimer(TimeSpan.FromSeconds(1), () =>
            {
                if (!_timerRunning) return false;
                _timerRemaining--;
                UpdateTimerLabel();
                if (_timerRemaining <= 0)
                {
                    _timerRunning = false;
                    _timerStartBtn.Text = "Старт";
                    _timerLabel.TextColor = ThemeHelper.Danger;
                    _statusLabel.Text = "⏰ Время вышло!";
                    try { Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(500)); } catch { }
                    return false;
                }
                return true;
            });
        }

        private void OnTimerResetClicked(object sender, EventArgs e)
        {
            _timerRunning = false;
            _timerRemaining = _timerSeconds;
            _timerStartBtn.Text = "Старт";
            _timerLabel.TextColor = ThemeHelper.Primary;
            UpdateTimerLabel();
            _statusLabel.Text = "";
        }

        private async void OnCloseClicked(object sender, EventArgs e)
        {
            if (Navigation != null) await Navigation.PopModalAsync();
        }

        private async void OnDoneClicked(object sender, EventArgs e)
        {
            if (CookingCompleted != null) CookingCompleted(_portions);
            if (Navigation != null) await Navigation.PopModalAsync();
        }
    }
}