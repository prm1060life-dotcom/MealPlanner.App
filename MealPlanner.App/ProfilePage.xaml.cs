using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;
using Microsoft.Maui.ApplicationModel.DataTransfer;

namespace MealPlanner.App
{
    public partial class ProfilePage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;
        private int _tab;
        private bool _loading;

        private readonly Dictionary<AllergyType, CheckBox> _allergyChecks =
            new Dictionary<AllergyType, CheckBox>();
        private readonly List<Button> _tabButtons = new List<Button>();
        private readonly Dictionary<DishCategory, Button> _likeButtons =
            new Dictionary<DishCategory, Button>();
        private readonly Dictionary<DishCategory, Button> _dislikeButtons =
            new Dictionary<DishCategory, Button>();

        private static readonly string[] TabTitles =
        {
            "📋 Данные", "⚠️ Аллергии", "👨‍👩‍👧 Семья", "😋 Вкусы", "💰 Бюджет", "⚙️ Ещё"
        };

        public ProfilePage(ProfileStorage storage)
        {
            InitializeComponent();
            _storage = storage;
            BuildTabs();
            FillPickers();
            BuildBackupSection();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            LoadAsync();
            AndroidThemeFix.ApplyToAll(this);
        }

        private void BuildTabs()
        {
            TabsStrip.Children.Clear();
            _tabButtons.Clear();

            for (int i = 0; i < TabTitles.Length; i++)
            {
                int idx = i;
                var btn = new Button
                {
                    Text = TabTitles[i],
                    FontSize = 12,
                    HeightRequest = 36,
                    CornerRadius = 12,
                    Padding = new Thickness(12, 0)
                };
                btn.Clicked += (s, e) => SelectTab(idx);
                _tabButtons.Add(btn);
                TabsStrip.Children.Add(btn);
            }
            SelectTab(0);
        }

        private void FillPickers()
        {
            GenderPicker.Items.Clear();
            GenderPicker.Items.Add("Мужской");
            GenderPicker.Items.Add("Женский");

            ActivityPicker.Items.Clear();
            ActivityPicker.Items.Add("Сидячий образ жизни");
            ActivityPicker.Items.Add("Лёгкая (1-3 трен./нед)");
            ActivityPicker.Items.Add("Средняя (3-5/нед)");
            ActivityPicker.Items.Add("Высокая (6-7/нед)");
            ActivityPicker.Items.Add("Очень высокая");

            GoalPicker.Items.Clear();
            GoalPicker.Items.Add("Похудение");
            GoalPicker.Items.Add("Поддержание веса");
            GoalPicker.Items.Add("Набор массы");

            MealsPicker.Items.Clear();
            MealsPicker.Items.Add("2 приёма");
            MealsPicker.Items.Add("3 приёма");
            MealsPicker.Items.Add("4 приёма");
            MealsPicker.Items.Add("5 приёмов");

            DietPicker.Items.Clear();
            DietPicker.Items.Add("Без ограничений");
            DietPicker.Items.Add("Вегетарианство");
            DietPicker.Items.Add("Веганство");
            DietPicker.Items.Add("Высокобелковое");
            DietPicker.Items.Add("Низкоуглеводное");
            DietPicker.Items.Add("Халяль");
            DietPicker.Items.Add("Кухня СССР");

            BudgetPeriodPicker.Items.Clear();
            BudgetPeriodPicker.Items.Add("На день");
            BudgetPeriodPicker.Items.Add("На неделю");
            BudgetPeriodPicker.Items.Add("На месяц");

            ThemePicker.Items.Clear();
            ThemePicker.Items.Add("Как в системе");
            ThemePicker.Items.Add("Светлая");
            ThemePicker.Items.Add("Тёмная");
            ThemePicker.SelectedIndex = ThemeHelper.GetSavedTheme();
        }

        private async void LoadAsync()
        {
            try
            {
                _loading = true;
                _profile = await _storage.LoadProfileAsync() ?? new UserProfile();
                _profile.EnsureFamily();

                AgeEntry.Text = _profile.Age > 0 ? _profile.Age.ToString() : "";
                WeightEntry.Text = _profile.WeightKg > 0 ? _profile.WeightKg.ToString("F0") : "";
                HeightEntry.Text = _profile.HeightCm > 0 ? _profile.HeightCm.ToString("F0") : "";
                GenderPicker.SelectedIndex = _profile.Gender == Gender.Male ? 0 : 1;
                ActivityPicker.SelectedIndex = (int)_profile.Activity;
                GoalPicker.SelectedIndex = (int)_profile.Goal;

                int mealsIdx = 1;
                switch (_profile.MealsPerDay)
                {
                    case 2: mealsIdx = 0; break;
                    case 4: mealsIdx = 2; break;
                    case 5: mealsIdx = 3; break;
                    default: mealsIdx = 1; break;
                }
                MealsPicker.SelectedIndex = mealsIdx;

                NoWhiteFishCheck.IsChecked = _profile.ExcludeWhiteFish;
                NoRedFishCheck.IsChecked = _profile.ExcludeRedFish;

                DietPicker.SelectedIndex = DietToIndex(_profile.Diet);
                ExcludedEntry.Text = _profile.ExcludedProducts ?? "";

                if (_profile.Budget != null)
                {
                    BudgetEntry.Text = _profile.Budget.Amount > 0
                        ? _profile.Budget.Amount.ToString("F2") : "";
                    BudgetPeriodPicker.SelectedIndex = (int)_profile.Budget.Period;
                }
                else
                {
                    BudgetPeriodPicker.SelectedIndex = 1;
                }

                UsePantryCheck.IsChecked = _profile.UsePantry;

                BuildAllergyRows();
                RenderTaste();
                UpdateNorm();
                UpdateFamilySummary();
                UpdateBudgetInfo();
                UpdatePantryInfo();

                _loading = false;
                StatusLabel.Text = "";
            }
            catch (Exception ex)
            {
                _loading = false;
                StatusLabel.Text = AppTexts.HumanError(ex);
            }
        }

        private static int DietToIndex(DietType d)
        {
            switch (d)
            {
                case DietType.Vegetarian: return 1;
                case DietType.Vegan: return 2;
                case DietType.HighProtein: return 3;
                case DietType.LowCarb: return 4;
                case DietType.Halal: return 5;
                case DietType.Soviet: return 6;
                default: return 0;
            }
        }

        private static DietType IndexToDiet(int i)
        {
            switch (i)
            {
                case 1: return DietType.Vegetarian;
                case 2: return DietType.Vegan;
                case 3: return DietType.HighProtein;
                case 4: return DietType.LowCarb;
                case 5: return DietType.Halal;
                case 6: return DietType.Soviet;
                default: return DietType.None;
            }
        }

        private void SelectTab(int index)
        {
            _tab = index;
            Tab0.IsVisible = index == 0;
            Tab1.IsVisible = index == 1;
            Tab2.IsVisible = index == 2;
            Tab3.IsVisible = index == 3;
            Tab4.IsVisible = index == 4;
            Tab5.IsVisible = index == 5;

            for (int i = 0; i < _tabButtons.Count; i++)
            {
                bool on = i == index;
                _tabButtons[i].BackgroundColor = on ? ThemeHelper.Primary : ThemeHelper.SurfaceAlt;
                _tabButtons[i].TextColor = on ? Colors.White : ThemeHelper.Text;
            }
        }

        private void BuildAllergyRows()
        {
            AllergyPanel.Children.Clear();
            _allergyChecks.Clear();

            foreach (var a in AllergyInfo.GetAll())
            {
                var captured = a;
                var check = new CheckBox
                {
                    Color = ThemeHelper.Danger,
                    IsChecked = _profile.Allergies != null && _profile.Allergies.Contains(a)
                };
                _allergyChecks[a] = check;

                var titleLabel = new Label
                {
                    Text = AllergyInfo.GetIcon(a) + "  " + AllergyInfo.GetTitle(a),
                    FontSize = 14,
                    VerticalOptions = LayoutOptions.Center
                };

                check.CheckedChanged += async (s, e) =>
                {
                    if (_loading) return;
                    if (_profile.Allergies == null) _profile.Allergies = new List<AllergyType>();

                    if (e.Value)
                    {
                        if (!_profile.Allergies.Contains(captured)) _profile.Allergies.Add(captured);
                    }
                    else
                    {
                        _profile.Allergies.Remove(captured);
                    }

                    _profile.SyncFromPrimary();
                    await _storage.SaveProfileAsync(_profile);
                    StatusLabel.Text = e.Value
                        ? "⚠️ Добавлено: " + AllergyInfo.GetTitle(captured)
                        : "Убрано: " + AllergyInfo.GetTitle(captured);
                };

                var row = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition(GridLength.Auto),
                        new ColumnDefinition(GridLength.Star)
                    },
                    ColumnSpacing = 8
                };
                row.Children.Add(check);
                Grid.SetColumn(titleLabel, 1);
                row.Children.Add(titleLabel);
                AllergyPanel.Children.Add(row);
            }
        }

        private async void OnFishExclusionChanged(object sender, CheckedChangedEventArgs e)
        {
            if (_loading || _profile == null) return;
            try
            {
                _profile.ExcludeWhiteFish = NoWhiteFishCheck.IsChecked;
                _profile.ExcludeRedFish = NoRedFishCheck.IsChecked;
                await _storage.SaveProfileAsync(_profile);

                if (_profile.ExcludeWhiteFish && _profile.ExcludeRedFish)
                    StatusLabel.Text = "🐟 Вся рыба исключена из меню";
                else if (_profile.ExcludeWhiteFish)
                    StatusLabel.Text = "🐟 Белая рыба исключена";
                else if (_profile.ExcludeRedFish)
                    StatusLabel.Text = "🍣 Красная рыба исключена";
                else
                    StatusLabel.Text = "Рыба разрешена вся";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void RenderTaste()
        {
            LikedPanel.Children.Clear();
            DislikedPanel.Children.Clear();
            _likeButtons.Clear();
            _dislikeButtons.Clear();

            if (_profile.Taste == null) _profile.Taste = new TasteProfile();
            if (_profile.Taste.LikedCategories == null)
                _profile.Taste.LikedCategories = new List<DishCategory>();
            if (_profile.Taste.DislikedCategories == null)
                _profile.Taste.DislikedCategories = new List<DishCategory>();

            foreach (var cat in DishCategories.All())
            {
                var captured = cat;

                var likeBtn = MakeCategoryButton(cat,
                    _profile.Taste.LikedCategories.Contains(cat), false);
                likeBtn.Clicked += async (s, e) =>
                {
                    bool now = !_profile.Taste.LikedCategories.Contains(captured);
                    if (now)
                    {
                        _profile.Taste.LikedCategories.Add(captured);
                        _profile.Taste.DislikedCategories.Remove(captured);
                    }
                    else
                    {
                        _profile.Taste.LikedCategories.Remove(captured);
                    }
                    ApplyButtonState(likeBtn, captured, now, false);
                    var db = _dislikeButtons.ContainsKey(captured) ? _dislikeButtons[captured] : null;
                    if (db != null) ApplyButtonState(db, captured, false, true);

                    _profile.Taste.SurveyCompleted = true;
                    _profile.SyncFromPrimary();
                    await _storage.SaveProfileAsync(_profile);
                    UpdateTasteSummary();
                    StatusLabel.Text = now ? "😋 Добавлено в любимое" : "Убрано из любимого";
                };
                _likeButtons[cat] = likeBtn;
                LikedPanel.Children.Add(likeBtn);

                var disBtn = MakeCategoryButton(cat,
                    _profile.Taste.DislikedCategories.Contains(cat), true);
                disBtn.Clicked += async (s, e) =>
                {
                    bool now = !_profile.Taste.DislikedCategories.Contains(captured);
                    if (now)
                    {
                        _profile.Taste.DislikedCategories.Add(captured);
                        _profile.Taste.LikedCategories.Remove(captured);
                    }
                    else
                    {
                        _profile.Taste.DislikedCategories.Remove(captured);
                    }
                    ApplyButtonState(disBtn, captured, now, true);
                    var lb = _likeButtons.ContainsKey(captured) ? _likeButtons[captured] : null;
                    if (lb != null) ApplyButtonState(lb, captured, false, false);

                    _profile.Taste.SurveyCompleted = true;
                    _profile.SyncFromPrimary();
                    await _storage.SaveProfileAsync(_profile);
                    UpdateTasteSummary();
                    StatusLabel.Text = now ? "🚫 Исключено из меню" : "Снова разрешено";
                };
                _dislikeButtons[cat] = disBtn;
                DislikedPanel.Children.Add(disBtn);
            }

            UpdateTasteSummary();
        }

        private Button MakeCategoryButton(DishCategory cat, bool on, bool danger)
        {
            var btn = new Button
            {
                FontSize = 14,
                HeightRequest = 46,
                CornerRadius = 10,
                Padding = new Thickness(12, 0),
                HorizontalOptions = LayoutOptions.Fill
            };
            ApplyButtonState(btn, cat, on, danger);
            return btn;
        }

        private void ApplyButtonState(Button btn, DishCategory cat, bool on, bool danger)
        {
            btn.Text = DishCategories.Icon(cat) + "   " + DishCategories.Title(cat) + (on ? "   ✓" : "");
            btn.BackgroundColor = on
                ? (danger ? ThemeHelper.Danger : ThemeHelper.Primary)
                : ThemeHelper.SurfaceAlt;
            btn.TextColor = on ? Colors.White : ThemeHelper.Text;
            btn.FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
        }

        private void UpdateTasteSummary()
        {
            if (_profile.Taste == null)
            {
                TasteSummaryLabel.Text = "Вкусы не настроены";
                return;
            }
            int liked = _profile.Taste.LikedCategories != null ? _profile.Taste.LikedCategories.Count : 0;
            int disliked = _profile.Taste.DislikedCategories != null ? _profile.Taste.DislikedCategories.Count : 0;
            TasteSummaryLabel.Text = "Люблю: " + liked + " категорий · Не ем: " + disliked;
        }

        private void UpdateNorm()
        {
            if (_profile.Age <= 0 || _profile.WeightKg <= 0 || _profile.HeightCm <= 0)
            {
                NormLabel.Text = "Заполни возраст, вес и рост";
                MacroLabel.Text = "";
                return;
            }
            var m = MacroCalculator.CalculateDaily(_profile);
            NormLabel.Text = m.Calories.ToString("F0") + " ккал/день · " + _profile.PeopleText;
            MacroLabel.Text = "Б " + m.Proteins.ToString("F0") + " г · Ж " +
                              m.Fats.ToString("F0") + " г · У " + m.Carbs.ToString("F0") + " г";
        }

        private void UpdateFamilySummary()
        {
            if (_profile.Family == null || _profile.Family.Count == 0)
            {
                FamilySummaryLabel.Text = "Только я";
                return;
            }
            int children = FamilyHelper.ChildCount(_profile.Family);
            FamilySummaryLabel.Text = _profile.PeopleCount + " чел." +
                (children > 0 ? " (детей: " + children + ")" : "");
        }

        private void UpdateBudgetInfo()
        {
            if (_profile.Budget == null || _profile.Budget.Amount <= 0)
            {
                BudgetDailyLabel.Text = "Бюджет не задан — стоимость показывается без ограничений";
                return;
            }
            decimal daily = _profile.Budget.GetDailyBudget();
            BudgetDailyLabel.Text = "Это " + daily.ToString("F2") + " р. в день на " +
                                    _profile.PeopleCount + " чел.";
        }

        private void UpdatePantryInfo()
        {
            PantryInfoLabel.Text = PantryCoverageCalculator.PantrySummary(_profile);
        }

        private static double ParseD(string s)
        {
            double v;
            if (string.IsNullOrWhiteSpace(s)) return 0;
            double.TryParse(s.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out v);
            return v;
        }

        private async void OnSaveDataClicked(object sender, EventArgs e)
        {
            try
            {
                int age;
                int.TryParse(AgeEntry.Text, out age);
                double w = ParseD(WeightEntry.Text);
                double h = ParseD(HeightEntry.Text);

                if (age < 10 || age > 100) { StatusLabel.Text = "⚠️ Возраст от 10 до 100 лет"; return; }
                if (w < 25 || w > 300) { StatusLabel.Text = "⚠️ Вес от 25 до 300 кг"; return; }
                if (h < 100 || h > 250) { StatusLabel.Text = "⚠️ Рост от 100 до 250 см"; return; }

                _profile.Age = age;
                _profile.WeightKg = w;
                _profile.HeightCm = h;
                _profile.Gender = GenderPicker.SelectedIndex == 0 ? Gender.Male : Gender.Female;
                _profile.Activity = (ActivityLevel)Math.Max(0, ActivityPicker.SelectedIndex);
                _profile.Goal = (Goal)Math.Max(0, GoalPicker.SelectedIndex);

                switch (MealsPicker.SelectedIndex)
                {
                    case 0: _profile.MealsPerDay = 2; break;
                    case 2: _profile.MealsPerDay = 4; break;
                    case 3: _profile.MealsPerDay = 5; break;
                    default: _profile.MealsPerDay = 3; break;
                }

                _profile.SyncFromPrimary();
                await _storage.SaveProfileAsync(_profile);

                UpdateNorm();
                UpdateFamilySummary();
                UpdateBudgetInfo();
                StatusLabel.Text = "✅ Данные сохранены";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async void OnSaveLimitsClicked(object sender, EventArgs e)
        {
            try
            {
                _profile.Diet = IndexToDiet(DietPicker.SelectedIndex);
                _profile.ExcludedProducts = (ExcludedEntry.Text ?? "").Trim();
                _profile.SyncFromPrimary();
                await _storage.SaveProfileAsync(_profile);
                StatusLabel.Text = "✅ Ограничения сохранены";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async void OnSaveBudgetClicked(object sender, EventArgs e)
        {
            try
            {
                decimal amount;
                decimal.TryParse((BudgetEntry.Text ?? "").Replace(',', '.'),
                    NumberStyles.Any, CultureInfo.InvariantCulture, out amount);

                if (amount < 0 || amount > 100000)
                {
                    StatusLabel.Text = "⚠️ Сумма от 0 до 100000";
                    return;
                }

                if (_profile.Budget == null) _profile.Budget = new BudgetSettings();
                _profile.Budget.Amount = amount;
                _profile.Budget.Period = (PlanPeriod)Math.Max(0, BudgetPeriodPicker.SelectedIndex);

                await _storage.SaveProfileAsync(_profile);
                UpdateBudgetInfo();
                StatusLabel.Text = "✅ Бюджет сохранён";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async void OnUsePantryChanged(object sender, CheckedChangedEventArgs e)
        {
            if (_loading || _profile == null) return;
            try
            {
                _profile.UsePantry = e.Value;
                await _storage.SaveProfileAsync(_profile);
                StatusLabel.Text = e.Value
                    ? "🏠 Меню будет учитывать продукты дома"
                    : "🛒 Меню без учёта кладовки";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void OnOpenFamilyClicked(object sender, EventArgs e)
        {
            RootPage.Go("family");
        }

        private async void OnTasteSurveyClicked(object sender, EventArgs e)
        {
            try
            {
                await Navigation.PushAsync(new TasteSurveyPage(_storage));
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void OnThemeChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            try
            {
                ThemeHelper.SetTheme(ThemePicker.SelectedIndex);
                BuildTabs();
                SelectTab(_tab);
                StatusLabel.Text = "Тема изменена";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void OnOpenSupportClicked(object sender, EventArgs e)
        {
            RootPage.Go("support");
        }

        private async void OnExportClicked(object sender, EventArgs e)
        {
            try
            {
                string pass = await DisplayPromptAsync("Пароль для копии",
                    "Придумай пароль (минимум 4 символа). Запомни его — без него копию не восстановить.",
                    "Далее", "Отмена", maxLength: 64);
                if (pass == null) return;
                if (pass.Length < 4) { StatusLabel.Text = "Пароль слишком короткий"; return; }

                var backup = new BackupService(_storage);
                string path = await backup.ExportAsync(pass);
                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = "Резервная копия MealPlanner",
                    File = new ShareFile(path)
                });
                StatusLabel.Text = "✅ Копия создана. Сохрани файл в надёжное место.";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void BuildBackupSection()
        {
            Tab5.Children.Add(new Label
            {
                Text = "🔐 Резервная копия",
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = ThemeHelper.Text,
                Margin = new Thickness(0, 12, 0, 0)
            });
            Tab5.Children.Add(new Label
            {
                Text = "Профиль, семья, кладовка, недели и рецепты — в одном зашифрованном файле. Пароль знаешь только ты.",
                FontSize = 12,
                TextColor = ThemeHelper.TextMuted
            });
            var import = new Button
            {
                Text = "📥 Импорт из файла",
                FontSize = 14,
                BackgroundColor = ThemeHelper.SurfaceAlt,
                TextColor = ThemeHelper.Text,
                CornerRadius = 12
            };
            import.Clicked += OnImportClicked;
            Tab5.Children.Add(import);
        }

        private async void OnImportClicked(object sender, EventArgs e)
        {
            bool ok = await BackupFlow.ImportWithUiAsync(this, _storage);
            if (ok)
            {
                StatusLabel.Text = "✅ Профиль восстановлен";
                LoadAsync();
            }
        }

        private async void OnDeleteAllClicked(object sender, EventArgs e)
        {
            bool confirm = await DisplayAlert("Удалить все данные?",
                "Будут безвозвратно удалены:\n" +
                "• профиль и параметры тела\n" +
                "• состав семьи\n" +
                "• аллергии и вкусы\n" +
                "• кладовка и остатки\n" +
                "• история готовки\n" +
                "• сохранённые планы недель\n\n" +
                "Это действие нельзя отменить.",
                "Удалить всё", "Отмена");
            if (!confirm) return;

            bool second = await DisplayAlert("Точно удалить?",
                "Последнее подтверждение. Все данные будут стёрты.",
                "Да, удалить", "Отмена");
            if (!second) return;

            try
            {
                await _storage.DeleteAllAsync();
                Preferences.Default.Remove("onboarding_done");
                Application.Current.MainPage = new NavigationPage(new OnboardingPage(_storage));
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }
    }
}