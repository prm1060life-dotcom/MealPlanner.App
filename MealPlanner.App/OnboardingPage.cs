using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public class OnboardingPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;

        private int _step;
        private int _totalSteps = 4;
        private int _memberIndex;
        private int _memberSubStep;

        private readonly List<FamilyMember> _extraMembers = new List<FamilyMember>();
        private readonly List<KeyValuePair<string, CheckBox>> _pantryChecks =
            new List<KeyValuePair<string, CheckBox>>();

        private readonly HorizontalStackLayout _stepsPanel;
        private readonly Label _titleLabel;
        private readonly Label _hintLabel;
        private readonly VerticalStackLayout _body;
        private readonly Label _statusLabel;
        private readonly Button _backBtn;
        private readonly Button _nextBtn;
        private readonly ScrollView _scroll;

        private Entry _ageEntry, _weightEntry, _heightEntry;
        private Picker _genderPicker, _activityPicker, _goalPicker;
        private Picker _peoplePicker;
        private Picker _mealsPicker;
        private Entry _budgetEntry;

        // Вкусы основного пользователя
        private readonly Dictionary<DishCategory, bool> _myLiked = new Dictionary<DishCategory, bool>();
        private readonly Dictionary<DishCategory, bool> _myDisliked = new Dictionary<DishCategory, bool>();
        private readonly Dictionary<AllergyType, CheckBox> _myAllergies = new Dictionary<AllergyType, CheckBox>();

        private Entry _mName, _mAge, _mWeight, _mHeight;
        private Picker _mGender, _mActivity, _mGoal;
        private CheckBox _mIsChild;
        private readonly Dictionary<AllergyType, CheckBox> _mAllergies = new Dictionary<AllergyType, CheckBox>();
        private readonly Dictionary<DishCategory, bool> _mLiked = new Dictionary<DishCategory, bool>();
        private readonly Dictionary<DishCategory, bool> _mDisliked = new Dictionary<DishCategory, bool>();

        private static readonly string[] QuickProducts =
        {
            "гречка","рис","макароны","овсяные хлопья","мука","сахар","соль",
            "молоко","творог","сметана","сыр","яйца","масло сливочное",
            "масло подсолнечное","картофель","морковь","лук","капуста",
            "куриное филе","говядина","томатная паста"
        };

        public OnboardingPage(ProfileStorage storage)
        {
            _storage = storage;
            Title = "Настройка";
            _profile = new UserProfile();

            foreach (var c in DishCategories.All())
            {
                _myLiked[c] = false;
                _myDisliked[c] = false;
            }

            _stepsPanel = new HorizontalStackLayout
            {
                Spacing = 6,
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 14)
            };

            _titleLabel = new Label { FontSize = 21, FontAttributes = FontAttributes.Bold };
            _hintLabel = new Label { FontSize = 11, TextColor = ThemeHelper.TextMuted };
            var header = new VerticalStackLayout
            {
                Padding = new Thickness(20, 0),
                Spacing = 4,
                Children = { _titleLabel, _hintLabel }
            };

            _body = new VerticalStackLayout { Padding = new Thickness(20, 10), Spacing = 8 };
            _scroll = new ScrollView { Content = _body };

            _statusLabel = new Label
            {
                FontSize = 11,
                TextColor = ThemeHelper.TextMuted,
                HorizontalOptions = LayoutOptions.Center
            };

            _backBtn = new Button { Text = "Назад", WidthRequest = 95, HeightRequest = 46 };
            _backBtn.Clicked += OnBackClicked;
            _nextBtn = new Button
            {
                Text = "Далее",
                HeightRequest = 46,
                BackgroundColor = ThemeHelper.Primary,
                TextColor = Colors.White,
                FontAttributes = FontAttributes.Bold
            };
            _nextBtn.Clicked += OnNextClicked;

            var buttons = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star)
                },
                ColumnSpacing = 10
            };
            buttons.Children.Add(_backBtn);
            Grid.SetColumn(_nextBtn, 1);
            buttons.Children.Add(_nextBtn);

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
            Grid.SetRow(_scroll, 2); grid.Children.Add(_scroll);
            Grid.SetRow(footer, 3); grid.Children.Add(footer);

            Content = grid;
            ShowStep(0);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            AndroidThemeFix.ApplyToAll(this);
        }

        private static Border FieldFrame(View content)
        {
            return new Border
            {
                BackgroundColor = ThemeHelper.FieldBg,
                Stroke = ThemeHelper.Border,
                StrokeThickness = 1,
                Padding = new Thickness(4, 0),
                HorizontalOptions = LayoutOptions.Fill,
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Content = content
            };
        }

        private static Label Caption(string text)
        {
            return new Label { Text = text, FontSize = 11, TextColor = ThemeHelper.TextMuted };
        }


        // КЛИКАБЕЛЬНАЯ кнопка категории
        // КЛИКАБЕЛЬНАЯ кнопка категории — обновляет только себя
        private Button CategoryButton(DishCategory cat, Dictionary<DishCategory, bool> dict,
            Dictionary<DishCategory, bool> opposite, bool danger)
        {
            bool on = dict.ContainsKey(cat) && dict[cat];
            var btn = new Button
            {
                Text = DishCategories.Icon(cat) + "   " + DishCategories.Title(cat) + (on ? "   ✓" : ""),
                FontSize = 15,
                HeightRequest = 52,
                CornerRadius = 12,
                Padding = new Thickness(14, 0),
                HorizontalOptions = LayoutOptions.Fill,
                BackgroundColor = on ? (danger ? ThemeHelper.Danger : ThemeHelper.Primary) : ThemeHelper.SurfaceAlt,
                TextColor = on ? Colors.White : ThemeHelper.Text,
                FontAttributes = on ? FontAttributes.Bold : FontAttributes.None
            };

            btn.Clicked += (s, e) =>
            {
                // переключаем состояние
                bool now = !(dict.ContainsKey(cat) && dict[cat]);
                dict[cat] = now;
                if (now && opposite != null) opposite[cat] = false;

                // обновляем ТОЛЬКО эту кнопку
                btn.Text = DishCategories.Icon(cat) + "   " + DishCategories.Title(cat) + (now ? "   ✓" : "");
                btn.BackgroundColor = now ? (danger ? ThemeHelper.Danger : ThemeHelper.Primary) : ThemeHelper.SurfaceAlt;
                btn.TextColor = now ? Colors.White : ThemeHelper.Text;
                btn.FontAttributes = now ? FontAttributes.Bold : FontAttributes.None;

                // сбрасываем противоположную кнопку если есть
                if (now && opposite != null) RefreshOpposite(cat);
            };

            _tasteButtons.Add(new TasteButtonRef { Category = cat, Button = btn, IsDanger = danger });
            return btn;
        }

        // Ссылки на кнопки для обновления противоположных
        private class TasteButtonRef
        {
            public DishCategory Category;
            public Button Button;
            public bool IsDanger;
        }

        private readonly List<TasteButtonRef> _tasteButtons = new List<TasteButtonRef>();

        private void RefreshOpposite(DishCategory cat)
        {
            foreach (var r in _tasteButtons)
            {
                if (r.Category != cat) continue;
                var dict = r.IsDanger ? CurrentDisliked() : CurrentLiked();
                bool on = dict.ContainsKey(cat) && dict[cat];
                r.Button.Text = DishCategories.Icon(cat) + "   " + DishCategories.Title(cat) + (on ? "   ✓" : "");
                r.Button.BackgroundColor = on ? (r.IsDanger ? ThemeHelper.Danger : ThemeHelper.Primary) : ThemeHelper.SurfaceAlt;
                r.Button.TextColor = on ? Colors.White : ThemeHelper.Text;
                r.Button.FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
            }
        }

        private Dictionary<DishCategory, bool> CurrentLiked()
        {
            // если сейчас шаг вкусов члена семьи — его словарь, иначе мой
            if (_step >= 4 && _step < 4 + _extraMembers.Count && _memberSubStep == 2)
                return _mLiked;
            return _myLiked;
        }

        private Dictionary<DishCategory, bool> CurrentDisliked()
        {
            if (_step >= 4 && _step < 4 + _extraMembers.Count && _memberSubStep == 2)
                return _mDisliked;
            return _myDisliked;
        }

        private void RebuildSteps()
        {
            _stepsPanel.Children.Clear();
            for (int i = 0; i < _totalSteps; i++)
            {
                _stepsPanel.Children.Add(new Border
                {
                    WidthRequest = 22,
                    HeightRequest = 5,
                    StrokeThickness = 0,
                    BackgroundColor = i <= _step ? ThemeHelper.Primary : ThemeHelper.SurfaceAlt,
                    StrokeShape = new RoundRectangle { CornerRadius = 3 }
                });
            }
        }

        private void ShowStep(int index)
        {
            _step = index;
            _body.Children.Clear();
            _tasteButtons.Clear();      
            RebuildSteps();

            _backBtn.IsVisible = index > 0;
            _nextBtn.Text = index == _totalSteps - 1 ? "Готово ✓" : "Далее";
            _statusLabel.Text = "Шаг " + (index + 1) + " из " + _totalSteps;

            // Структура шагов:
            // 0 = мои данные, 1 = мои аллергии, 2 = мои вкусы, 3 = сколько человек
            // 4..N = члены семьи, N+1 = кладовка
            if (index == 0) BuildMyData();
            else if (index == 1) BuildMyAllergies();
            else if (index == 2) BuildMyTaste();
            else if (index == 3) BuildPeopleCount();
            else if (index >= 4 && index < 4 + _extraMembers.Count)
            {
                _memberIndex = index - 4;
                BuildMemberStep();
            }
            else BuildPantry();

            _scroll.ScrollToAsync(0, 0, false);
            AndroidThemeFix.ApplyToAll(this);
        }

        private void BuildMyData()
        {
            _titleLabel.Text = "👋 Расскажи о себе";
            _hintLabel.Text = "Данные хранятся только на телефоне в зашифрованном виде.";

            _ageEntry = new Entry
            {
                Placeholder = "например 30",
                Keyboard = Keyboard.Numeric,
                Text = _profile.Age > 0 ? _profile.Age.ToString() : ""
            };
            _weightEntry = new Entry
            {
                Placeholder = "70",
                Keyboard = Keyboard.Numeric,
                Text = _profile.WeightKg > 0 ? _profile.WeightKg.ToString("F0") : ""
            };
            _heightEntry = new Entry
            {
                Placeholder = "175",
                Keyboard = Keyboard.Numeric,
                Text = _profile.HeightCm > 0 ? _profile.HeightCm.ToString("F0") : ""
            };

            _genderPicker = new Picker();
            _genderPicker.Items.Add("Мужской");
            _genderPicker.Items.Add("Женский");
            _genderPicker.SelectedIndex = _profile.Gender == Gender.Male ? 0 : 1;

            _activityPicker = new Picker();
            _activityPicker.Items.Add("Сидячий образ жизни");
            _activityPicker.Items.Add("Лёгкая (1-3 трен./нед)");
            _activityPicker.Items.Add("Средняя (3-5/нед)");
            _activityPicker.Items.Add("Высокая (6-7/нед)");
            _activityPicker.Items.Add("Очень высокая");
            _activityPicker.SelectedIndex = (int)_profile.Activity;

            _goalPicker = new Picker();
            _goalPicker.Items.Add("Похудение");
            _goalPicker.Items.Add("Поддержание веса");
            _goalPicker.Items.Add("Набор массы");
            _goalPicker.SelectedIndex = (int)_profile.Goal;

            _body.Children.Add(Caption("Возраст"));
            _body.Children.Add(FieldFrame(_ageEntry));

            _mealsPicker = new Picker();
            _mealsPicker.Items.Add("2 приёма пищи");
            _mealsPicker.Items.Add("3 приёма пищи");
            _mealsPicker.Items.Add("4 приёма пищи");
            _mealsPicker.Items.Add("5 приёмов пищи");
            int meals = _profile.MealsPerDay;
            if (meals < 2 || meals > 5) meals = 3;
            _mealsPicker.SelectedIndex = meals - 2;
            _body.Children.Add(Caption("Приёмов пищи в день"));
            _body.Children.Add(FieldFrame(_mealsPicker));

            var wh = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
                ColumnSpacing = 10
            };
            var wCol = new VerticalStackLayout { Spacing = 4 };
            wCol.Children.Add(Caption("Вес, кг"));
            wCol.Children.Add(FieldFrame(_weightEntry));
            wh.Children.Add(wCol);
            var hCol = new VerticalStackLayout { Spacing = 4 };
            hCol.Children.Add(Caption("Рост, см"));
            hCol.Children.Add(FieldFrame(_heightEntry));
            Grid.SetColumn(hCol, 1);
            wh.Children.Add(hCol);
            _body.Children.Add(wh);

            _body.Children.Add(Caption("Пол"));
            _body.Children.Add(FieldFrame(_genderPicker));
            _body.Children.Add(Caption("Активность"));
            _body.Children.Add(FieldFrame(_activityPicker));
            _body.Children.Add(Caption("Цель"));
            _body.Children.Add(FieldFrame(_goalPicker));
        }

        private void BuildMyAllergies()
        {
            _titleLabel.Text = "⚠️ Мои аллергии";
            _hintLabel.Text = "Отметь всё, что нельзя. Можно пропустить.";

            _myAllergies.Clear();
            foreach (var a in AllergyInfo.GetAll())
            {
                var check = new CheckBox
                {
                    Color = ThemeHelper.Danger,
                    IsChecked = _profile.Allergies != null && _profile.Allergies.Contains(a)
                };
                _myAllergies[a] = check;

                var row = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
                };
                row.Children.Add(check);
                var lbl = new Label
                {
                    Text = AllergyInfo.GetIcon(a) + "  " + AllergyInfo.GetTitle(a),
                    FontSize = 14,
                    VerticalOptions = LayoutOptions.Center
                };
                Grid.SetColumn(lbl, 1);
                row.Children.Add(lbl);
                _body.Children.Add(row);
            }
        }

        private void BuildMyTaste()
        {
            _tasteButtons.Clear();

            _titleLabel.Text = "😋 Мои вкусы";
            _hintLabel.Text = "Нажимай на категории. Можно пропустить.";

            _body.Children.Add(new Label
            {
                Text = "Люблю:",
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                Margin = new Thickness(0, 4, 0, 4)
            });

            foreach (var cat in DishCategories.All())
                _body.Children.Add(CategoryButton(cat, _myLiked, _myDisliked, false));

            _body.Children.Add(new Label
            {
                Text = "Не ем:",
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                Margin = new Thickness(0, 12, 0, 4)
            });

            foreach (var cat in DishCategories.All())
                _body.Children.Add(CategoryButton(cat, _myDisliked, _myLiked, true));
        }

        private void BuildPeopleCount()
        {
            _titleLabel.Text = "👨‍👩‍👧 Кто с тобой?";
            _hintLabel.Text = "Для каждого настроим данные, аллергии и вкусы.";

            _peoplePicker = new Picker();
            _peoplePicker.Items.Add("Только я");
            _peoplePicker.Items.Add("2 человека");
            _peoplePicker.Items.Add("3 человека");
            _peoplePicker.Items.Add("4 человека");
            _peoplePicker.Items.Add("5 человек");
            _peoplePicker.SelectedIndex = Math.Max(0, _extraMembers.Count);

            _budgetEntry = new Entry
            {
                Placeholder = "Сумма в BYN на неделю",
                Keyboard = Keyboard.Numeric
            };

            _body.Children.Add(Caption("Планирую питание для"));
            _body.Children.Add(FieldFrame(_peoplePicker));
            _body.Children.Add(Caption("Бюджет на продукты (можно пропустить)"));
            _body.Children.Add(FieldFrame(_budgetEntry));
            _body.Children.Add(Caption("Далее по очереди спросим данные каждого члена семьи."));
        }

        private void BuildMemberStep()
        {
            var m = _extraMembers[_memberIndex];
            string who = "Человек " + (_memberIndex + 2);

            if (_memberSubStep == 0)
            {
                _titleLabel.Text = "👤 " + who + ": данные";
                _hintLabel.Text = "Отметь если это ребёнок — формула расчёта будет другой.";

                _mName = new Entry { Placeholder = "Имя", Text = m.Name };
                _mAge = new Entry
                {
                    Placeholder = "лет",
                    Keyboard = Keyboard.Numeric,
                    Text = m.Age > 0 ? m.Age.ToString() : ""
                };
                _mWeight = new Entry
                {
                    Placeholder = "кг",
                    Keyboard = Keyboard.Numeric,
                    Text = m.WeightKg > 0 ? m.WeightKg.ToString("F0") : ""
                };
                _mHeight = new Entry
                {
                    Placeholder = "см",
                    Keyboard = Keyboard.Numeric,
                    Text = m.HeightCm > 0 ? m.HeightCm.ToString("F0") : ""
                };

                _mIsChild = new CheckBox { IsChecked = m.IsChild, Color = ThemeHelper.Primary };

                _mGender = new Picker();
                _mGender.Items.Add("Мужской");
                _mGender.Items.Add("Женский");
                _mGender.SelectedIndex = m.Gender == Gender.Male ? 0 : 1;

                _mActivity = new Picker();
                _mActivity.Items.Add("Сидячий образ жизни");
                _mActivity.Items.Add("Лёгкая активность");
                _mActivity.Items.Add("Средняя активность");
                _mActivity.Items.Add("Высокая активность");
                _mActivity.Items.Add("Очень высокая");
                _mActivity.SelectedIndex = (int)m.Activity;

                _mGoal = new Picker();
                _mGoal.Items.Add("Похудение");
                _mGoal.Items.Add("Поддержание веса");
                _mGoal.Items.Add("Набор массы");
                _mGoal.SelectedIndex = (int)m.Goal;

                var childRow = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) },
                    ColumnSpacing = 8
                };
                childRow.Children.Add(_mIsChild);
                var childLbl = new Label
                {
                    Text = "Это ребёнок (до 18 лет)",
                    FontSize = 15,
                    VerticalOptions = LayoutOptions.Center
                };
                Grid.SetColumn(childLbl, 1);
                childRow.Children.Add(childLbl);
                _body.Children.Add(childRow);

                _body.Children.Add(Caption("Имя"));
                _body.Children.Add(FieldFrame(_mName));
                _body.Children.Add(Caption("Возраст"));
                _body.Children.Add(FieldFrame(_mAge));

                var wh = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) },
                    ColumnSpacing = 10
                };
                var wCol = new VerticalStackLayout { Spacing = 4 };
                wCol.Children.Add(Caption("Вес, кг"));
                wCol.Children.Add(FieldFrame(_mWeight));
                wh.Children.Add(wCol);
                var hCol = new VerticalStackLayout { Spacing = 4 };
                hCol.Children.Add(Caption("Рост, см"));
                hCol.Children.Add(FieldFrame(_mHeight));
                Grid.SetColumn(hCol, 1);
                wh.Children.Add(hCol);
                _body.Children.Add(wh);

                _body.Children.Add(Caption("Пол"));
                _body.Children.Add(FieldFrame(_mGender));
                _body.Children.Add(Caption("Активность"));
                _body.Children.Add(FieldFrame(_mActivity));
                _body.Children.Add(Caption("Цель"));
                _body.Children.Add(FieldFrame(_mGoal));
            }
            else if (_memberSubStep == 1)
            {
                _titleLabel.Text = "⚠️ " + m.DisplayName + ": аллергии";
                _hintLabel.Text = "Аллергии любого члена семьи исключаются из общего меню.";

                _mAllergies.Clear();
                foreach (var a in AllergyInfo.GetAll())
                {
                    var check = new CheckBox
                    {
                        Color = ThemeHelper.Danger,
                        IsChecked = m.Allergies != null && m.Allergies.Contains(a)
                    };
                    _mAllergies[a] = check;

                    var row = new Grid
                    {
                        ColumnDefinitions = new ColumnDefinitionCollection
                        { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
                    };
                    row.Children.Add(check);
                    var lbl = new Label
                    {
                        Text = AllergyInfo.GetIcon(a) + "  " + AllergyInfo.GetTitle(a),
                        FontSize = 14,
                        VerticalOptions = LayoutOptions.Center
                    };
                    Grid.SetColumn(lbl, 1);
                    row.Children.Add(lbl);
                    _body.Children.Add(row);
                }
            }
            else
            {
                _tasteButtons.Clear();

                _titleLabel.Text = "😋 " + m.DisplayName + ": вкусы";
                _hintLabel.Text = "Нажимай на категории. Можно пропустить.";

                if (m.Taste == null) m.Taste = new TasteProfile();

                // заполняем словари из профиля один раз
                _mLiked.Clear();
                _mDisliked.Clear();
                foreach (var cat in DishCategories.All())
                {
                    _mLiked[cat] = m.Taste.LikedCategories != null && m.Taste.LikedCategories.Contains(cat);
                    _mDisliked[cat] = m.Taste.DislikedCategories != null && m.Taste.DislikedCategories.Contains(cat);
                }

                _body.Children.Add(new Label
                {
                    Text = "Любит:",
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    Margin = new Thickness(0, 4, 0, 4)
                });

                foreach (var cat in DishCategories.All())
                    _body.Children.Add(CategoryButton(cat, _mLiked, _mDisliked, false));

                _body.Children.Add(new Label
                {
                    Text = "Не ест:",
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold,
                    Margin = new Thickness(0, 12, 0, 4)
                });

                foreach (var cat in DishCategories.All())
                    _body.Children.Add(CategoryButton(cat, _mDisliked, _mLiked, true));
            }
        }

        private void BuildPantry()
        {
            _titleLabel.Text = "🏠 Что есть дома?";
            _hintLabel.Text = "Меню будет строиться из этих продуктов.";

            _pantryChecks.Clear();
            foreach (var name in QuickProducts)
            {
                var check = new CheckBox { Color = ThemeHelper.Primary };
                _pantryChecks.Add(new KeyValuePair<string, CheckBox>(name, check));

                var row = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }
                };
                row.Children.Add(check);
                var lbl = new Label
                {
                    Text = char.ToUpper(name[0]) + name.Substring(1),
                    FontSize = 15,
                    VerticalOptions = LayoutOptions.Center
                };
                Grid.SetColumn(lbl, 1);
                row.Children.Add(lbl);
                _body.Children.Add(row);
            }
        }

        private static double ParseD(string s)
        {
            double v;
            if (string.IsNullOrWhiteSpace(s)) return 0;
            double.TryParse(s.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out v);
            return v;
        }

        private void OnBackClicked(object sender, EventArgs e)
        {
            if (_step >= 4 && _step < 4 + _extraMembers.Count)
            {
                if (_memberSubStep > 0) { _memberSubStep--; ShowStep(_step); return; }
                if (_memberIndex > 0)
                {
                    _memberIndex--;
                    _memberSubStep = 2;
                    ShowStep(4 + _memberIndex);
                    return;
                }
                ShowStep(3);
                return;
            }
            if (_step > 0) ShowStep(_step - 1);
        }

        private async void OnNextClicked(object sender, EventArgs e)
        {
            try
            {
                if (_step == 0)
                {
                    int age; int.TryParse(_ageEntry.Text, out age);
                    double w = ParseD(_weightEntry.Text);
                    double h = ParseD(_heightEntry.Text);

                    if (age < 10 || age > 100) { _statusLabel.Text = "⚠️ Возраст от 10 до 100 лет"; return; }
                    if (w < 25 || w > 300) { _statusLabel.Text = "⚠️ Вес от 25 до 300 кг"; return; }
                    if (h < 100 || h > 250) { _statusLabel.Text = "⚠️ Рост от 100 до 250 см"; return; }

                    _profile.Age = age;
                    _profile.WeightKg = w;
                    _profile.HeightCm = h;
                    _profile.Gender = _genderPicker.SelectedIndex == 0 ? Gender.Male : Gender.Female;
                    _profile.Activity = (ActivityLevel)Math.Max(0, _activityPicker.SelectedIndex);
                    _profile.Goal = (Goal)Math.Max(0, _goalPicker.SelectedIndex);
                    _profile.MealsPerDay = Math.Max(2, Math.Min(5, _mealsPicker.SelectedIndex + 2));

                    ShowStep(1);
                    return;
                }

                if (_step == 1)
                {
                    _profile.Allergies = new List<AllergyType>();
                    foreach (var kv in _myAllergies)
                        if (kv.Value.IsChecked) _profile.Allergies.Add(kv.Key);
                    ShowStep(2);
                    return;
                }

                if (_step == 2)
                {
                    if (_profile.Taste == null) _profile.Taste = new TasteProfile();
                    _profile.Taste.LikedCategories = new List<DishCategory>();
                    _profile.Taste.DislikedCategories = new List<DishCategory>();
                    foreach (var kv in _myLiked) if (kv.Value) _profile.Taste.LikedCategories.Add(kv.Key);
                    foreach (var kv in _myDisliked) if (kv.Value) _profile.Taste.DislikedCategories.Add(kv.Key);
                    _profile.Taste.SurveyCompleted = true;
                    _profile.Taste.SurveyDate = DateTime.Now;
                    ShowStep(3);
                    return;
                }

                if (_step == 3)
                {
                    int people = _peoplePicker.SelectedIndex + 1;
                    int extra = people - 1;

                    while (_extraMembers.Count < extra)
                    {
                        _extraMembers.Add(new FamilyMember
                        {
                            Name = "",
                            IsChild = false,
                            Age = 30,
                            WeightKg = 65,
                            HeightCm = 170,
                            Gender = _extraMembers.Count % 2 == 0 ? Gender.Female : Gender.Male,
                            Activity = ActivityLevel.Moderate,
                            Goal = Goal.Maintain,
                            Taste = new TasteProfile()
                        });
                    }
                    while (_extraMembers.Count > extra)
                        _extraMembers.RemoveAt(_extraMembers.Count - 1);

                    decimal budget;
                    decimal.TryParse((_budgetEntry.Text ?? "").Replace(',', '.'),
                        NumberStyles.Any, CultureInfo.InvariantCulture, out budget);
                    _profile.Budget = new BudgetSettings { Amount = budget, Period = PlanPeriod.Week };

                    _totalSteps = 4 + _extraMembers.Count + 1;

                    if (_extraMembers.Count > 0)
                    {
                        _memberIndex = 0;
                        _memberSubStep = 0;
                        _mLiked.Clear();
                        _mDisliked.Clear();
                        ShowStep(4);
                    }
                    else ShowStep(4);
                    return;
                }

                if (_step >= 4 && _step < 4 + _extraMembers.Count)
                {
                    var m = _extraMembers[_memberIndex];

                    if (_memberSubStep == 0)
                    {
                        int age; int.TryParse(_mAge.Text, out age);
                        double w = ParseD(_mWeight.Text);
                        double h = ParseD(_mHeight.Text);

                        if (age < 1 || age > 100) { _statusLabel.Text = "⚠️ Возраст от 1 до 100 лет"; return; }
                        if (w < 5 || w > 300) { _statusLabel.Text = "⚠️ Вес от 5 до 300 кг"; return; }
                        if (h < 50 || h > 250) { _statusLabel.Text = "⚠️ Рост от 50 до 250 см"; return; }

                        m.Name = (_mName.Text ?? "").Trim();
                        m.Age = age;
                        m.WeightKg = w;
                        m.HeightCm = h;
                        m.IsChild = _mIsChild.IsChecked || age < 18;
                        m.Gender = _mGender.SelectedIndex == 0 ? Gender.Male : Gender.Female;
                        m.Activity = (ActivityLevel)Math.Max(0, _mActivity.SelectedIndex);
                        m.Goal = m.IsChild ? Goal.Maintain : (Goal)Math.Max(0, _mGoal.SelectedIndex);

                        _memberSubStep = 1;
                        ShowStep(_step);
                        return;
                    }

                    if (_memberSubStep == 1)
                    {
                        m.Allergies = new List<AllergyType>();
                        foreach (var kv in _mAllergies)
                            if (kv.Value.IsChecked) m.Allergies.Add(kv.Key);

                        _memberSubStep = 2;
                        _mLiked.Clear();
                        _mDisliked.Clear();
                        ShowStep(_step);
                        return;
                    }

                    if (m.Taste == null) m.Taste = new TasteProfile();
                    m.Taste.LikedCategories = new List<DishCategory>();
                    m.Taste.DislikedCategories = new List<DishCategory>();
                    foreach (var kv in _mLiked) if (kv.Value) m.Taste.LikedCategories.Add(kv.Key);
                    foreach (var kv in _mDisliked) if (kv.Value) m.Taste.DislikedCategories.Add(kv.Key);
                    m.Taste.SurveyCompleted = true;

                    if (_memberIndex + 1 < _extraMembers.Count)
                    {
                        _memberIndex++;
                        _memberSubStep = 0;
                        _mLiked.Clear();
                        _mDisliked.Clear();
                        ShowStep(4 + _memberIndex);
                    }
                    else ShowStep(4 + _extraMembers.Count);
                    return;
                }

                await FinishAsync();
            }
            catch (Exception ex) { _statusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async System.Threading.Tasks.Task FinishAsync()
        {
            _nextBtn.IsEnabled = false;
            _statusLabel.Text = "Сохраняю...";

            try
            {
                _profile.Family = new List<FamilyMember>();
                _profile.Family.Add(new FamilyMember
                {
                    Name = "Я",
                    IsPrimary = true,
                    IsChild = _profile.Age < 18,
                    Age = _profile.Age,
                    WeightKg = _profile.WeightKg,
                    HeightCm = _profile.HeightCm,
                    Gender = _profile.Gender,
                    Activity = _profile.Activity,
                    Goal = _profile.Goal,
                    Allergies = new List<AllergyType>(_profile.Allergies),
                    Taste = _profile.Taste
                });

                foreach (var m in _extraMembers) _profile.Family.Add(m);

                _profile.Pantry = new List<PantryItem>();
                foreach (var pair in _pantryChecks)
                {
                    if (!pair.Value.IsChecked) continue;
                    var item = new PantryItem
                    {
                        Name = pair.Key,
                        Canonical = IngredientNormalizer.Normalize(pair.Key),
                        AmountGrams = 500,
                        AddedAt = DateTime.Now
                    };
                    ShelfLife.Apply(item);
                    _profile.Pantry.Add(item);
                }
                _profile.UsePantry = _profile.Pantry.Count > 0;

                await _storage.SaveProfileAsync(_profile);
                Preferences.Default.Set("onboarding_done", true);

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