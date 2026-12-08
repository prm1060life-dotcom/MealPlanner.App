using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public class TasteSurveyPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;
        private int _step;

        private readonly Dictionary<DishCategory, bool> _liked = new Dictionary<DishCategory, bool>();
        private readonly Dictionary<DishCategory, bool> _disliked = new Dictionary<DishCategory, bool>();
        private readonly Dictionary<DishCategory, bool> _often = new Dictionary<DishCategory, bool>();

        private readonly HorizontalStackLayout _stepsPanel;
        private readonly Label _titleLabel;
        private readonly Label _hintLabel;
        private readonly VerticalStackLayout _optionsPanel;
        private readonly Label _statusLabel;
        private readonly Button _backBtn;
        private readonly Button _skipBtn;
        private readonly Button _nextBtn;

        private static readonly string[] Titles =
        {
            "Что тебе нравится?", "Что не любишь?", "Что хочешь есть чаще?"
        };

        private static readonly string[] Hints =
        {
            "Отметь категории блюд, которые любишь. Меню будет чаще их предлагать.",
            "Отметь то, что не ешь. Эти блюда почти не будут попадать в меню.",
            "Из того, что нравится — что хотелось бы видеть чаще?"
        };

        public TasteSurveyPage(ProfileStorage storage)
        {
            _storage = storage;
            Title = "Твои вкусы";

            foreach (var c in DishCategories.All())
            {
                _liked[c] = false;
                _disliked[c] = false;
                _often[c] = false;
            }

            _stepsPanel = new HorizontalStackLayout
            {
                Spacing = 8,
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 14)
            };
            for (int i = 0; i < 3; i++)
            {
                _stepsPanel.Children.Add(new Border
                {
                    WidthRequest = 32,
                    HeightRequest = 6,
                    StrokeThickness = 0,
                    BackgroundColor = ThemeHelper.SurfaceAlt,
                    StrokeShape = new RoundRectangle { CornerRadius = 3 }
                });
            }

            _titleLabel = new Label { FontSize = 22, FontAttributes = FontAttributes.Bold };
            _hintLabel = new Label { FontSize = 11, TextColor = ThemeHelper.TextMuted };

            var header = new VerticalStackLayout
            {
                Padding = new Thickness(20, 0),
                Spacing = 4,
                Children = { _titleLabel, _hintLabel }
            };

            _optionsPanel = new VerticalStackLayout { Padding = new Thickness(20, 10), Spacing = 6 };
            var scroll = new ScrollView { Content = _optionsPanel };

            _statusLabel = new Label
            {
                FontSize = 11,
                TextColor = ThemeHelper.TextMuted,
                HorizontalOptions = LayoutOptions.Center
            };

            _backBtn = new Button { Text = "Назад", WidthRequest = 90, HeightRequest = 44 };
            _backBtn.Clicked += OnBackClicked;
            _skipBtn = new Button { Text = "Пропустить", HeightRequest = 44 };
            _skipBtn.Clicked += OnSkipClicked;
            _nextBtn = new Button
            {
                Text = "Далее",
                WidthRequest = 110,
                HeightRequest = 44,
                BackgroundColor = ThemeHelper.Primary,
                TextColor = Colors.White
            };
            _nextBtn.Clicked += OnNextClicked;

            var buttons = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 8,
                Children = { _backBtn, _skipBtn, _nextBtn }
            };
            Grid.SetColumn(_skipBtn, 1);
            Grid.SetColumn(_nextBtn, 2);

            var footer = new VerticalStackLayout
            {
                Padding = new Thickness(20, 12),
                Spacing = 8,
                Children = { _statusLabel, buttons }
            };

            var grid = new Grid
            {
                RowDefinitions = new RowDefinitionCollection
                {
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Auto),
                    new RowDefinition(GridLength.Star),
                    new RowDefinition(GridLength.Auto)
                }
            };
            grid.Children.Add(_stepsPanel);
            Grid.SetRow(header, 1); grid.Children.Add(header);
            Grid.SetRow(scroll, 2); grid.Children.Add(scroll);
            Grid.SetRow(footer, 3); grid.Children.Add(footer);

            Content = grid;
            ShowStep(0);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            LoadAsync();
        }

        private async void LoadAsync()
        {
            try
            {
                _profile = await _storage.LoadProfileAsync() ?? new UserProfile();
                if (_profile.Taste == null) _profile.Taste = new TasteProfile();

                if (_profile.Taste.LikedCategories != null)
                    foreach (var c in _profile.Taste.LikedCategories)
                        if (_liked.ContainsKey(c)) _liked[c] = true;
                if (_profile.Taste.DislikedCategories != null)
                    foreach (var c in _profile.Taste.DislikedCategories)
                        if (_disliked.ContainsKey(c)) _disliked[c] = true;
                if (_profile.Taste.OftenCategories != null)
                    foreach (var c in _profile.Taste.OftenCategories)
                        if (_often.ContainsKey(c)) _often[c] = true;

                BuildOptions();
            }
            catch (Exception ex) { _statusLabel.Text = AppTexts.HumanError(ex); }
        }

        private Dictionary<DishCategory, bool> CurrentDict()
        {
            if (_step == 0) return _liked;
            if (_step == 1) return _disliked;
            return _often;
        }

        private void BuildOptions()
        {
            _optionsPanel.Children.Clear();
            var dict = CurrentDict();

            foreach (var cat in DishCategories.All())
            {
                if (_step == 2 && (!_liked[cat] || _disliked[cat])) continue;

                var captured = cat;
                bool on = dict[cat];

                var row = new Border
                {
                    BackgroundColor = on ? ThemeHelper.Primary : ThemeHelper.Surface,
                    StrokeThickness = 0,
                    Padding = new Thickness(14, 12),
                    StrokeShape = new RoundRectangle { CornerRadius = 12 },
                    HorizontalOptions = LayoutOptions.Fill
                };

                var g = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition(new GridLength(36)),
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    },
                    ColumnSpacing = 10
                };

                g.Children.Add(new Label
                {
                    Text = DishCategories.Icon(cat),
                    FontSize = 22,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Center
                });

                var nameLbl = new Label
                {
                    Text = DishCategories.Title(cat),
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = on ? Colors.White : ThemeHelper.Text,
                    VerticalOptions = LayoutOptions.Center
                };
                Grid.SetColumn(nameLbl, 1); g.Children.Add(nameLbl);

                var mark = new Label
                {
                    Text = on ? "✓" : "",
                    FontSize = 18,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White,
                    VerticalOptions = LayoutOptions.Center
                };
                Grid.SetColumn(mark, 2); g.Children.Add(mark);

                row.Content = g;

                var tap = new TapGestureRecognizer();
                tap.Tapped += (s, e) =>
                {
                    dict[captured] = !dict[captured];
                    if (_step == 0 && dict[captured]) _disliked[captured] = false;
                    if (_step == 1 && dict[captured]) { _liked[captured] = false; _often[captured] = false; }
                    BuildOptions();
                };
                row.GestureRecognizers.Add(tap);
                _optionsPanel.Children.Add(row);
            }

            if (_step == 2 && _optionsPanel.Children.Count == 0)
            {
                _optionsPanel.Children.Add(new Label
                {
                    Text = "Ты не отметил любимых категорий. Можно пропустить этот шаг.",
                    FontSize = 11,
                    TextColor = ThemeHelper.TextMuted
                });
            }
        }

        private void ShowStep(int index)
        {
            _step = index;
            _titleLabel.Text = Titles[index];
            _hintLabel.Text = Hints[index];

            for (int i = 0; i < _stepsPanel.Children.Count; i++)
            {
                var b = _stepsPanel.Children[i] as Border;
                if (b != null)
                    b.BackgroundColor = i <= index ? ThemeHelper.Primary : ThemeHelper.SurfaceAlt;
            }

            _backBtn.IsVisible = index > 0;
            _nextBtn.Text = index == 2 ? "Готово ✓" : "Далее";
            _statusLabel.Text = "Шаг " + (index + 1) + " из 3";
            BuildOptions();
        }

        private void OnBackClicked(object sender, EventArgs e)
        {
            if (_step > 0) ShowStep(_step - 1);
        }

        private async void OnSkipClicked(object sender, EventArgs e)
        {
            if (_step < 2) ShowStep(_step + 1);
            else await FinishAsync();
        }

        private async void OnNextClicked(object sender, EventArgs e)
        {
            if (_step < 2) ShowStep(_step + 1);
            else await FinishAsync();
        }

        private async System.Threading.Tasks.Task FinishAsync()
        {
            try
            {
                _nextBtn.IsEnabled = false;
                _statusLabel.Text = "Сохраняю...";

                if (_profile == null) _profile = await _storage.LoadProfileAsync() ?? new UserProfile();
                if (_profile.Taste == null) _profile.Taste = new TasteProfile();

                var t = _profile.Taste;
                t.LikedCategories = new List<DishCategory>();
                t.DislikedCategories = new List<DishCategory>();
                t.OftenCategories = new List<DishCategory>();
                t.RarelyCategories = new List<DishCategory>();

                foreach (var kv in _liked) if (kv.Value) t.LikedCategories.Add(kv.Key);
                foreach (var kv in _disliked) if (kv.Value) t.DislikedCategories.Add(kv.Key);
                foreach (var kv in _often) if (kv.Value) t.OftenCategories.Add(kv.Key);

                t.SurveyCompleted = true;
                t.SurveyDate = DateTime.Now;

                await _storage.SaveProfileAsync(_profile);

                if (Navigation != null && Navigation.NavigationStack.Count > 1)
                    await Navigation.PopAsync();
                else
                    Application.Current.MainPage = new RootPage(_storage);
            }
            catch (Exception ex)
            {
                _statusLabel.Text = AppTexts.HumanError(ex);
                _nextBtn.IsEnabled = true;
            }
        }
    }
}