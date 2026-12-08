using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using MealPlanner.App.Controls;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;
using MealPlanner.Services;

namespace MealPlanner.App
{
    public partial class WeekPlanningPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;
        private List<DateTime> _weekStarts;
        private List<DayPlan> _plan;
        private int _currentDay;
        private MenuPlanner _planner;
        private ProductCache _cache;
        private PriceService _prices;
        private bool _loading;
        private bool _buyEverything;
        private bool _askedPantry;

        public WeekPlanningPage(ProfileStorage storage)
        {
            InitializeComponent();
            _storage = storage;
            _planner = new MenuPlanner();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            LoadAsync();
            AndroidThemeFix.ApplyToAll(this);
        }

        private async void LoadAsync()
        {
            try
            {
                _loading = true;
                _profile = await _storage.LoadProfileAsync() ?? new UserProfile();
                _profile.EnsureFamily();

                
                _cache = new ProductCache(System.IO.Path.Combine(FileSystem.AppDataDirectory, "prices.db"));
                _prices = new PriceService(_cache);

                _weekStarts = WeekHelper.AvailableWeekStarts();
                WeekPicker.Items.Clear();
                foreach (var ws in _weekStarts)
                    WeekPicker.Items.Add(WeekHelper.WeekLabel(ws));

                WeekPicker.SelectedIndex = WeekHelper.IsPlanningDay ? 1 : 0;
                _loading = false;

                PantryStatusLabel.Text = "🏠 " + PantryCoverageCalculator.PantrySummary(_profile);
                RenderSavedWeeks();

                // Загружаем существующий план если есть
                var ws2 = SelectedWeekStart();
                var existing = WeekHelper.FindByStart(_profile.PlannedWeeks, ws2);
                if (existing != null)
                {
                    var recipes = RecipeRepository.GetAll();
                    _plan = await Task.Run(() => _planner.BuildPlanFrom(_profile, ws2, 7, recipes));
                    WeekHelper.ApplyTo(existing, _plan, recipes);
                    _currentDay = 0;
                    RenderDays();
                    RenderDay();
                    RenderWeekTotal();
                    UpdateCoverage();
                    WeekStatusLabel.Text = existing.StatusText + " · " + existing.CreatedAt.ToString("dd.MM HH:mm");
                    StatusLabel.Text = "План загружен — можно менять блюда";
                }
                else
                {
                    WeekStatusLabel.Text = "Не спланировано. Выбери режим ниже.";
                    MealsPanel.Children.Clear();
                    DaysStrip.Children.Clear();
                    CoverageLabel.Text = "";
                    StatusLabel.Text = "Нажми «Автоматически» или «Вручную»";
                }
            }
            catch (Exception ex)
            {
                _loading = false;
                StatusLabel.Text = AppTexts.HumanError(ex);
            }
        }

        private DateTime SelectedWeekStart()
        {
            int idx = WeekPicker.SelectedIndex;
            if (idx < 0 || _weekStarts == null || idx >= _weekStarts.Count)
                return WeekHelper.CurrentWeekStart;
            return _weekStarts[idx];
        }

        private async void OnWeekChanged(object sender, EventArgs e)
        {
            if (_loading) return;
            await ReloadSelectedWeek();
        }

        private async Task ReloadSelectedWeek()
        {
            try
            {
                var ws = SelectedWeekStart();
                var existing = WeekHelper.FindByStart(_profile.PlannedWeeks, ws);
                if (existing == null)
                {
                    _plan = null;
                    MealsPanel.Children.Clear();
                    DaysStrip.Children.Clear();
                    CoverageLabel.Text = "";
                    WeekStatusLabel.Text = "Не спланировано. Выбери режим ниже.";
                    StatusLabel.Text = "Нажми «Автоматически» или «Вручную»";
                    return;
                }

                var recipes = RecipeRepository.GetAll();
                _plan = await Task.Run(() => _planner.BuildPlanFrom(_profile, ws, 7, recipes));
                WeekHelper.ApplyTo(existing, _plan, recipes);
                _currentDay = 0;
                RenderDays();
                RenderDay();
                RenderWeekTotal();
                UpdateCoverage();
                WeekStatusLabel.Text = existing.StatusText;
                StatusLabel.Text = "План загружен";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        // === ПРОВЕРКА КЛАДОВКИ ПЕРЕД ПЛАНИРОВАНИЕМ ===
        private async Task<bool> EnsurePantryDecision()
        {
            if (_askedPantry) return true;

            bool ready = PantryCoverageCalculator.IsPantryReady(_profile);

            if (!ready)
            {
                string action = await DisplayActionSheet(
                    "Кладовка почти пуста\n\n" +
                    "Чтобы составить меню из домашних продуктов, нужно отметить что есть дома " +
                    "(минимум 5 позиций).\n\nИли можно планировать закупку всех продуктов с нуля.",
                    "Отмена", null,
                    "🏠 Заполнить кладовку",
                    "🛒 Закупать всё (кладовку не учитывать)");

                if (action == "🏠 Заполнить кладовку")
                {
                    RootPage.Go("pantry");
                    return false;
                }
                if (action == null || action == "Отмена") return false;

                _buyEverything = true;
                _planner.UsePantry = false;
                _planner.MinPantryCoverage = 0;
                _askedPantry = true;
                return true;
            }

            string summary = PantryCoverageCalculator.PantrySummary(_profile);
            bool hasLeft = PantryCoverageCalculator.HasLeftovers(_profile);

            string msg = "В кладовке: " + summary + "\n\n";
            if (hasLeft) msg += "🍲 Есть готовые остатки — они будут использованы первыми.\n\n";
            msg += "Учитывать домашние продукты при составлении меню?\n" +
                   "Меню будет минимум на 80% из того, что есть дома.";

            string choice = await DisplayActionSheet(msg, "Отмена", null,
                "✅ Да, из кладовки (минимум 80%)",
                "🛒 Нет, закупать всё");

            if (choice == null || choice == "Отмена") return false;

            _buyEverything = choice.StartsWith("🛒");
            _planner.UsePantry = !_buyEverything;
            _planner.MinPantryCoverage = _buyEverything ? 0 : 80.0;
            _profile.UsePantry = !_buyEverything;
            _askedPantry = true;
            return true;
        }

        // === АВТОМАТИЧЕСКИЙ РЕЖИМ ===
        private async void OnAutoClicked(object sender, EventArgs e)
        {
            try
            {
                if (!await EnsurePantryDecision()) return;

                StatusLabel.Text = "Составляю неделю...";
                var ws = SelectedWeekStart();
                var recipes = RecipeRepository.GetAll();

                _planner.PrioritizeLeftovers = PantryCoverageCalculator.HasLeftovers(_profile);

                _plan = await Task.Run(() => _planner.BuildPlanFrom(_profile, ws, 7, recipes));

                _currentDay = 0;
                RenderDays();
                RenderDay();
                RenderWeekTotal();
                UpdateCoverage();

                var cov = PantryCoverageCalculator.ForPlan(_plan, 7,
                    _profile.UsePantry ? PantryHelper.ToDict(_profile.Pantry) : new Dictionary<string, double>());

                WeekStatusLabel.Text = "Черновик — не сохранён";
                StatusLabel.Text = "✅ Готово · " + cov.Text + " · меняй блюда удержанием";

                if (!_buyEverything && cov.Percent < 80)
                {
                    await DisplayAlert("Покрытие ниже цели",
                        "Из кладовки получилось " + cov.Percent.ToString("F0") + "% вместо 80%.\n\n" +
                        "Причина: в кладовке не хватает разнообразия для полноценного меню.\n\n" +
                        "Докупить: " + string.Join(", ", cov.MissingNames.Take(8)),
                        "Понятно");
                }
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        // === РУЧНОЙ РЕЖИМ ===
        private async void OnManualClicked(object sender, EventArgs e)
        {
            try
            {
                if (!await EnsurePantryDecision()) return;

                var ws = SelectedWeekStart();
                var recipes = RecipeRepository.GetAll();

                // Создаём пустой каркас недели
                _plan = await Task.Run(() => _planner.BuildPlanFrom(_profile, ws, 7, recipes));

                // Очищаем блюда — пользователь выберет сам
                foreach (var day in _plan)
                    foreach (var meal in day.Meals)
                        meal.Dishes = new List<MealDish>();

                _currentDay = 0;
                RenderDays();
                RenderManualDay();
                RenderWeekTotal();
                UpdateCoverage();

                WeekStatusLabel.Text = "Ручной режим — выбери блюда";
                StatusLabel.Text = "Нажимай «＋ Добавить блюдо» в каждом приёме";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void RenderManualDay()
        {
            if (_plan == null || _currentDay >= _plan.Count) return;
            var day = _plan[_currentDay];

            DayInfoLabel.Text = RussianDates.DayLabel(day.Date) + " · " +
                                day.TotalCalories.ToString("F0") + " ккал";

            MealsPanel.Children.Clear();

            for (int i = 0; i < day.Meals.Count; i++)
            {
                int mi = i;
                var meal = day.Meals[i];

                var card = new Border
                {
                    Style = (Style)Application.Current.Resources["Card"],
                    Margin = new Thickness(0, 0, 0, 8),
                    Padding = new Thickness(12)
                };
                var layout = new VerticalStackLayout { Spacing = 6 };

                layout.Children.Add(new Label
                {
                    Text = meal.MealName + " · цель " + meal.TargetCalories.ToString("F0") + " ккал",
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold
                });

                // Уже выбранные блюда
                for (int d = 0; d < meal.Dishes.Count; d++)
                {
                    int di = d;
                    var dish = meal.Dishes[d];
                    if (dish.Recipe == null) continue;

                    var row = new Grid
                    {
                        ColumnDefinitions = new ColumnDefinitionCollection
                        {
                            new ColumnDefinition(GridLength.Star),
                            new ColumnDefinition(GridLength.Auto)
                        },
                        ColumnSpacing = 6
                    };

                    var pantryDict = _profile.UsePantry ? PantryHelper.ToDict(_profile.Pantry)
                                                        : new Dictionary<string, double>();
                    var cov = PantryCoverageCalculator.ForRecipe(dish.Recipe, dish.Portion, pantryDict);

                    var info = new VerticalStackLayout { Spacing = 1 };
                    info.Children.Add(new Label { Text = dish.Recipe.Title, FontSize = 14 });
                    info.Children.Add(new Label
                    {
                        Text = dish.Calories.ToString("F0") + " ккал · " +
                               dish.Portion.ToString("0.##") + " пор · " + cov.Text,
                        FontSize = 11,
                        TextColor = ThemeHelper.TextMuted
                    });
                    row.Children.Add(info);

                    var delBtn = new Button
                    {
                        Text = "✕",
                        WidthRequest = 32,
                        HeightRequest = 32,
                        Padding = new Thickness(0),
                        CornerRadius = 8,
                        FontSize = 13,
                        BackgroundColor = ThemeHelper.SurfaceAlt,
                        TextColor = ThemeHelper.Danger
                    };
                    delBtn.Clicked += (s, ev) =>
                    {
                        meal.Dishes.RemoveAt(di);
                        RenderManualDay();
                        RenderWeekTotal();
                        UpdateCoverage();
                    };
                    Grid.SetColumn(delBtn, 1);
                    row.Children.Add(delBtn);

                    layout.Children.Add(row);
                }

                double current = meal.Calories;
                double left = meal.TargetCalories - current;
                var addBtn = new Button
                {
                    Text = left > 50
                        ? "＋ Добавить блюдо (осталось " + left.ToString("F0") + " ккал)"
                        : "＋ Добавить блюдо",
                    FontSize = 13,
                    HeightRequest = 38,
                    CornerRadius = 10,
                    BackgroundColor = ThemeHelper.Primary,
                    TextColor = Colors.White
                };
                addBtn.Clicked += async (s, ev) => await AddDishManually(day, mi);
                layout.Children.Add(addBtn);

                card.Content = layout;
                MealsPanel.Children.Add(card);
            }
        }

        private async Task AddDishManually(DayPlan day, int mealIndex)
        {
            var meal = day.Meals[mealIndex];
            var recipes = RecipeRepository.GetAll();
            var suitable = recipes.Where(r => _planner.IsSuitable(r, _profile)).ToList();

            // Выбор типа
            var roles = new List<DishRole>();
            var opts = new List<string>();
            opts.Add("🎯 Любой тип");
            roles.Add(DishRole.Other);

            var counts = new Dictionary<DishRole, int>();
            foreach (var r in suitable)
            {
                var role = DishCompatibility.DetectRole(r.Title);
                if (!counts.ContainsKey(role)) counts[role] = 0;
                counts[role]++;
            }

            foreach (var role in new[] { DishRole.Soup, DishRole.Main, DishRole.Protein,
                DishRole.Garnish, DishRole.Salad, DishRole.Porridge, DishRole.Curd,
                DishRole.Bakery, DishRole.Drink })
            {
                int c;
                if (!counts.TryGetValue(role, out c) || c == 0) continue;
                opts.Add(DishCompatibility.RoleName(role) + " (" + c + ")");
                roles.Add(role);
            }

            string tp = await DisplayActionSheet(meal.MealName + ": какое блюдо добавить?",
                "Отмена", null, opts.ToArray());
            if (tp == null || tp == "Отмена") return;

            int ti = opts.IndexOf(tp);
            bool anyType = ti == 0;
            DishRole wanted = roles[ti];

            double need = Math.Max(50, meal.TargetCalories - meal.Calories);
            var pantryDict = _profile.UsePantry ? PantryHelper.ToDict(_profile.Pantry)
                                                : new Dictionary<string, double>();
            var existingRoles = meal.Dishes.Where(x => x.Recipe != null)
                .Select(x => DishCompatibility.DetectRole(x.Recipe.Title)).ToList();
            var usedIds = new HashSet<int>(meal.Dishes.Where(x => x.Recipe != null)
                .Select(x => x.Recipe.Id));

            var cands = new List<KeyValuePair<double, MealDish>>();
            var covMap = new Dictionary<int, double>();

            foreach (var r in suitable)
            {
                if (usedIds.Contains(r.Id)) continue;
                var role = DishCompatibility.DetectRole(r.Title);
                if (!anyType && role != wanted) continue;
                if (!DishCompatibility.FitsMealStrict(r, meal.MealName, _profile.MealsPerDay)) continue;

                bool ok = true;
                foreach (var er in existingRoles)
                    if (!DishCompatibility.Compatible(role, er)) { ok = false; break; }
                if (!ok) continue;

                double portion = Math.Round(need / Math.Max(1, r.Calories) * 4) / 4.0;
                if (portion < 0.25) portion = 0.25;
                if (portion > 10) portion = 10;

                var cov = PantryCoverageCalculator.ForRecipe(r, portion, pantryDict);
                double urg = PantryCoverageCalculator.UrgencyBonus(r, _profile.Pantry);
                double score = Math.Abs(r.Calories * portion - need) * 0.4
                             - cov.Percent * 0.6 - urg;

                cands.Add(new KeyValuePair<double, MealDish>(score,
                    new MealDish { Recipe = r, Portion = portion }));
                covMap[r.Id] = cov.Percent;
            }

            if (cands.Count == 0)
            {
                await DisplayAlert("Нет вариантов", "Подходящих блюд не нашлось. Попробуй другой тип.", "OK");
                return;
            }

            var sorted = cands.OrderBy(x => x.Key).Take(20).ToList();
            var list = new List<string>();
            foreach (var c in sorted)
            {
                double cov = covMap[c.Value.Recipe.Id];
                string mark = cov >= 99 ? " ✅" : cov >= 80 ? " 🟢" : cov >= 50 ? " 🟡" : " 🔴";
                string title = c.Value.Recipe.Title;
                if (title.Length > 32) title = title.Substring(0, 32) + "…";
                list.Add(title + mark + "\n   " + c.Value.Calories.ToString("F0") + " ккал · " +
                         c.Value.Portion.ToString("0.##") + " пор · " + cov.ToString("F0") + "% из дома");
            }

            string pick = await DisplayActionSheet(
                "Лучшие по составу кладовки\n✅ всё есть · 🟢 ≥80% · 🟡 ≥50% · 🔴 мало",
                "Отмена", null, list.ToArray());
            if (pick == null || pick == "Отмена") return;

            int idx = list.IndexOf(pick);
            if (idx < 0 || idx >= sorted.Count) return;

            meal.Dishes.Add(sorted[idx].Value);
            RenderManualDay();
            RenderWeekTotal();
            UpdateCoverage();
            StatusLabel.Text = "✅ Блюдо добавлено";
        }

        private void UpdateCoverage()
        {
            if (_plan == null) { CoverageLabel.Text = ""; return; }
            var dict = _profile.UsePantry ? PantryHelper.ToDict(_profile.Pantry)
                                          : new Dictionary<string, double>();
            var cov = PantryCoverageCalculator.ForPlan(_plan, 7, dict);

            if (_buyEverything)
            {
                CoverageLabel.Text = "🛒 Закупка всех продуктов";
                CoverageLabel.TextColor = ThemeHelper.TextMuted;
                return;
            }

            CoverageLabel.Text = "🏠 " + cov.Text;
            CoverageLabel.TextColor = cov.Percent >= 80 ? ThemeHelper.Primary
                : cov.Percent >= 60 ? ThemeHelper.Warning : ThemeHelper.Danger;
        }

        private void RenderDays()
        {
            DaysStrip.Children.Clear();
            if (_plan == null) return;

            for (int i = 0; i < _plan.Count; i++)
            {
                int idx = i;
                bool sel = i == _currentDay;
                var btn = new Button
                {
                    Text = RussianDates.PillLabel(_plan[i].Date),
                    FontSize = 12,
                    CornerRadius = 12,
                    HeightRequest = 36,
                    Padding = new Thickness(12, 0),
                    BackgroundColor = sel ? ThemeHelper.Primary : ThemeHelper.SurfaceAlt,
                    TextColor = sel ? Colors.White : ThemeHelper.Text
                };
                btn.Clicked += (s, e) =>
                {
                    _currentDay = idx;
                    RenderDays();
                    if (IsManualMode()) RenderManualDay(); else RenderDay();
                };
                DaysStrip.Children.Add(btn);
            }
        }

        private bool IsManualMode()
        {
            if (_plan == null) return false;
            foreach (var d in _plan)
                foreach (var m in d.Meals)
                    if (m.Dishes.Count == 0) return true;
            return false;
        }

        private void RenderDay()
        {
            if (_plan == null || _currentDay >= _plan.Count) return;
            var day = _plan[_currentDay];

            var dp = _prices.DayPrice(day);
            var pantryDict = _profile.UsePantry ? PantryHelper.ToDict(_profile.Pantry)
                                                : new Dictionary<string, double>();
            var cov = PantryCoverageCalculator.ForDay(day, pantryDict);

            DayInfoLabel.Text = RussianDates.DayLabel(day.Date) + " · " +
                                day.TotalCalories.ToString("F0") + " ккал · " + dp.Text +
                                " · " + cov.Percent.ToString("F0") + "% из дома";

            var cb = new MealCardCallbacks
            {
                RebuildMeal = i =>
                {
                    _planner.RebuildMeal(day, i, _profile, RecipeRepository.GetAll());
                    RenderDay(); RenderWeekTotal(); UpdateCoverage();
                    StatusLabel.Text = "Приём пересобран";
                },
                ReplaceDish = async (m, d) =>
                {
                    await DishPicker.PickAsync(this, day, m, d, _profile, _planner, _storage,
                        () => { RenderDay(); RenderWeekTotal(); UpdateCoverage(); });
                },
                ToggleFavorite = async (m, d) =>
                {
                    var r = day.Meals[m].Dishes[d].Recipe;
                    if (r == null) return;
                    _profile.ToggleFavorite(r.Id);
                    await _storage.SaveProfileAsync(_profile);
                    StatusLabel.Text = _profile.IsFavorite(r.Id) ? "❤️ В любимых" : "🤍 Убрано";
                    RenderDay();
                },
                ToggleCooked = (m, d) => { StatusLabel.Text = "Готовку отмечаем в день приготовления"; },
                OpenRecipe = async (m, d) =>
                {
                    var dish = day.Meals[m].Dishes[d];
                    var r = dish.Recipe;
                    if (r == null) return;
                    string ings = r.Ingredients != null
                        ? string.Join("\n", r.Ingredients.Select(x =>
                            "• " + IngredientNormalizer.DisplayName(x.ProductName) + " — " +
                            (x.AmountGrams * dish.Portion).ToString("F0") + " г"))
                        : "";
                    string note = _profile.GetNote(r.Id);
                    string notePart = string.IsNullOrEmpty(note) ? "" : "\n\n📝 " + note;
                    await DisplayAlert(r.Title, ings + notePart, "Закрыть");
                },
                ShowPrice = async i =>
                {
                    var meal = day.Meals[i];
                    var p = _prices.MealPrice(meal);
                    var lines = meal.Dishes.Where(x => x.Recipe != null)
                        .Select(x => "• " + x.Recipe.Title + ": " + _prices.DishPrice(x).Text);
                    await DisplayAlert(meal.MealName, p.Text + "\n\n" + string.Join("\n", lines), "Закрыть");
                },
                ShowPortions = async (m, d) =>
                {
                    var meal = day.Meals[m];
                    if (d < 0)
                    {
                        var split = PortionSplitter.SplitMeal(meal, _profile);
                        var lines = new List<string>();
                        foreach (var mt in split.Members)
                        {
                            lines.Add(mt.Summary);
                            for (int j = 0; j < mt.Dishes.Count && j < meal.Dishes.Count; j++)
                            {
                                var recipe = meal.Dishes[j].Recipe;
                                if (recipe == null) continue;
                                lines.Add("   • " + recipe.Title + " — " +
                                    mt.Dishes[j].Portions.ToString("0.##") + " пор.");
                            }
                            lines.Add("");
                        }
                        await DisplayAlert("Кому сколько", string.Join("\n", lines), "Закрыть");
                    }
                    else
                    {
                        var dish = meal.Dishes[d];
                        if (dish.Recipe == null) return;
                        var parts = PortionSplitter.SplitDish(dish, _profile);
                        await DisplayAlert(dish.Recipe.Title,
                            string.Join("\n", parts.Select(p => p.DetailedLine)), "Закрыть");
                    }
                },
                ShowDishMenu = async (m, d) =>
                {
                    await DishActions.ShowAsync(this, day, m, d, _profile, _planner, _storage,
                        () => { RenderDay(); RenderWeekTotal(); UpdateCoverage(); });
                }
            };

            MealsPanel.Children.Clear();
            for (int i = 0; i < day.Meals.Count; i++)
                MealsPanel.Children.Add(MealCardBuilder.Build(day, i, _profile, _prices, cb));
        }

        private void RenderWeekTotal()
        {
            if (_plan == null) return;
            var total = _prices.RangePrice(_plan, 7);
            decimal budget = _profile.Budget != null ? _profile.Budget.GetDailyBudget() * 7 : 0;
            string txt = "Неделя: " + total.Cost.ToString("F2") + " р.";
            if (budget > 0)
            {
                if (total.Cost > budget) txt += " ⚠️ +" + (total.Cost - budget).ToString("F2");
                else txt += " ✅";
            }
            WeekTotalLabel.Text = txt;
        }

        private async void OnRebuildDayClicked(object sender, EventArgs e)
        {
            if (_plan == null || _currentDay >= _plan.Count) return;
            try
            {
                if (!await EnsurePantryDecision()) return;
                StatusLabel.Text = "Пересобираю день...";
                var day = _plan[_currentDay];
                _planner.RebuildDay(day, _profile, RecipeRepository.GetAll());
                if (IsManualMode()) RenderManualDay(); else RenderDay();
                RenderWeekTotal();
                UpdateCoverage();
                StatusLabel.Text = "✅ День пересобран";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            if (_plan == null) { StatusLabel.Text = "Сначала составь меню"; return; }

            foreach (var d in _plan)
                foreach (var m in d.Meals)
                    if (m.Dishes.Count == 0)
                    {
                        await DisplayAlert("Не заполнено",
                            "В плане есть пустые приёмы пищи (" + RussianDates.DayLabel(d.Date) +
                            ", " + m.MealName + ").\n\nДобавь блюда или используй авторежим.", "OK");
                        return;
                    }

            try
            {
                var ws = SelectedWeekStart();
                var existing = WeekHelper.FindByStart(_profile.PlannedWeeks, ws);
                if (existing != null) _profile.PlannedWeeks.Remove(existing);

                var pw = WeekHelper.FromPlan(_plan, ws, false);
                _profile.PlannedWeeks.Add(pw);
                await _storage.SaveProfileAsync(_profile);

                WeekStatusLabel.Text = pw.StatusText + " · " + pw.CreatedAt.ToString("dd.MM HH:mm");
                RenderSavedWeeks();
                StatusLabel.Text = "✅ Неделя " + pw.RangeText + " сохранена";

                bool shop = await DisplayAlert("План сохранён",
                    "Меню на " + pw.RangeText + " готово.\n\nПосмотреть список покупок?",
                    "Да, показать", "Позже");
                if (shop)
                {
                    PendingPlan.Set(_plan);
                    RootPage.Go("shopping");
                }
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void OnShoppingClicked(object sender, EventArgs e)
        {
            if (_plan == null) { StatusLabel.Text = "Сначала составь меню"; return; }
            PendingPlan.Set(_plan);
            RootPage.Go("shopping");
        }

        private void RenderSavedWeeks()
        {
            SavedWeeksPanel.Children.Clear();
            var plans = _profile.PlannedWeeks;
            if (plans == null || plans.Count == 0)
            {
                NoPlansLabel.IsVisible = true;
                NoPlansLabel.Text = "Пока нет запланированных недель. Составь первую ниже.";
                return;
            }

            NoPlansLabel.IsVisible = false;

            foreach (var pw in plans.OrderByDescending(x => x.WeekStart).ToList())
            {
                var captured = pw;
                bool isCurrent = _plan != null && _plan.Count > 0 &&
                                 WeekHelper.CurrentWeekStartOf(_plan[0].Date) == captured.WeekStart.Date;

                var row = new Border
                {
                    BackgroundColor = isCurrent ? ThemeHelper.SurfaceAlt : Colors.Transparent,
                    Stroke = ThemeHelper.Border,
                    StrokeThickness = 1,
                    Padding = new Thickness(10, 8),
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                    HorizontalOptions = LayoutOptions.Fill
                };

                var grid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto),
                        new ColumnDefinition(GridLength.Auto)
                    },
                    ColumnSpacing = 6
                };

                var info = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
                info.Children.Add(new Label
                {
                    Text = captured.RangeText,
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold
                });
                info.Children.Add(new Label
                {
                    Text = captured.StatusText + " · " + captured.CreatedAt.ToString("dd.MM HH:mm"),
                    FontSize = 11,
                    TextColor = ThemeHelper.TextMuted
                });
                grid.Children.Add(info);

                var openBtn = new Button
                {
                    Text = "Открыть",
                    FontSize = 12,
                    HeightRequest = 34,
                    Padding = new Thickness(10, 0),
                    CornerRadius = 8,
                    BackgroundColor = ThemeHelper.Primary,
                    TextColor = Colors.White
                };
                openBtn.Clicked += async (s, e) => await OpenSavedWeek(captured);
                Grid.SetColumn(openBtn, 1);
                grid.Children.Add(openBtn);

                var delBtn = new Button
                {
                    Text = "🗑",
                    FontSize = 14,
                    WidthRequest = 34,
                    HeightRequest = 34,
                    Padding = new Thickness(0),
                    CornerRadius = 8,
                    BackgroundColor = ThemeHelper.SurfaceAlt,
                    TextColor = ThemeHelper.Danger
                };
                delBtn.Clicked += async (s, e) =>
                {
                    bool ok = await DisplayAlert("Удалить план?",
                        "План на " + captured.RangeText + " будет удалён.", "Удалить", "Отмена");
                    if (!ok) return;
                    _profile.PlannedWeeks.Remove(captured);
                    await _storage.SaveProfileAsync(_profile);
                    RenderSavedWeeks();
                    StatusLabel.Text = "План удалён";
                };
                Grid.SetColumn(delBtn, 2);
                grid.Children.Add(delBtn);

                row.Content = grid;
                SavedWeeksPanel.Children.Add(row);
            }
        }

        private async Task OpenSavedWeek(PlannedWeek pw)
        {
            try
            {
                StatusLabel.Text = "Загружаю план...";

                for (int i = 0; i < _weekStarts.Count; i++)
                {
                    if (_weekStarts[i].Date == pw.WeekStart.Date)
                    {
                        _loading = true;
                        WeekPicker.SelectedIndex = i;
                        _loading = false;
                        break;
                    }
                }

                var recipes = RecipeRepository.GetAll();
                _plan = await Task.Run(() => _planner.BuildPlanFrom(_profile, pw.WeekStart, 7, recipes));
                WeekHelper.ApplyTo(pw, _plan, recipes);

                _currentDay = 0;
                RenderDays();
                RenderDay();
                RenderWeekTotal();
                RenderSavedWeeks();
                UpdateCoverage();

                WeekStatusLabel.Text = pw.StatusText + " · " + pw.CreatedAt.ToString("dd.MM HH:mm");

                // Если есть остатки — предлагаем переприоритизировать
                if (PantryCoverageCalculator.HasLeftovers(_profile))
                {
                    bool reprio = await DisplayAlert("Есть готовые остатки 🍲",
                        "В холодильнике остались приготовленные блюда.\n\n" +
                        "Пересобрать план так, чтобы использовать их первыми?",
                        "Да, пересобрать", "Оставить как есть");
                    if (reprio)
                    {
                        _planner.PrioritizeLeftovers = true;
                        _planner.UsePantry = true;
                        _planner.MinPantryCoverage = 80;
                        _plan = await Task.Run(() => _planner.BuildPlanFrom(_profile, pw.WeekStart, 7, recipes));
                        RenderDays(); RenderDay(); RenderWeekTotal(); UpdateCoverage();
                        StatusLabel.Text = "✅ План пересобран с приоритетом остатков";
                        return;
                    }
                }

                StatusLabel.Text = "✅ План открыт — можно менять блюда";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }
    }
}