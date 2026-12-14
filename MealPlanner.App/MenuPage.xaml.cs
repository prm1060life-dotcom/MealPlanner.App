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
    public partial class MenuPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;
        private List<DayPlan> _plan;
        private int _currentDay;
        private MenuPlanner _planner;
        private ProductCache _cache;
        private PriceService _prices;
        private CalorieRing _ring;
        private bool _initialized;
        private bool _refreshing;
        private readonly LoadingOverlay _loading = new LoadingOverlay();

        public MenuPage(ProfileStorage storage)
        {
            InitializeComponent();

            if (Content is Grid rootGrid)
            {
                rootGrid.Children.Add(_loading);
                Grid.SetRowSpan(_loading, rootGrid.RowDefinitions.Count);
            }

            _storage = storage;
            _planner = new MenuPlanner();
            _ring = new CalorieRing(76);
            RingHost.Content = _ring;

            Loaded += async (s, e) =>
            {
                if (_initialized) return;
                _initialized = true;
                await InitAsync();
            };

            Application.Current.RequestedThemeChanged += (s, e) =>
            {
                if (_plan != null) { RenderDaysStrip(); RenderDay(); }
            };

            Refresher.Command = new Command(async () =>
            {
                try
                {
                    PriceStatusLabel.Text = "Обновляю цены...";
                    if (_plan != null)
                    {
                        var ings = _prices.IngredientsOf(_plan, _plan.Count);
                        await _prices.ForceRefreshAsync(ings,
                            new Progress<string>(s => PriceStatusLabel.Text = s));
                        RenderDay();
                    }
                    PriceStatusLabel.Text = _prices.StatusText;
                    StatusLabel.Text = "Цены обновлены · товаров: " + _cache.Count();
                }
                catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
                finally { Refresher.IsRefreshing = false; }
            });
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            AndroidThemeFix.ApplyToAll(this);
        }

        private void ShowLoading(string text)
        {
            LoadingPanel.IsVisible = true;
            LoadingSpinner.IsRunning = true;
            LoadingLabel.Text = text;
        }

        private void HideLoading()
        {
            LoadingSpinner.IsRunning = false;
            LoadingPanel.IsVisible = false;
        }

        private int GetSelectedDays()
        {
            return 1;
        }

        private async Task InitAsync()
        {
            try
            {
                _loading.Show("Загружаю профиль...");

                string pricesDbPath = System.IO.Path.Combine(FileSystem.AppDataDirectory, "prices.db");

                // Защита: если файла нет, создаём пустую БД
                if (!System.IO.File.Exists(pricesDbPath))
                {
                    try
                    {
                        var dir = System.IO.Path.GetDirectoryName(pricesDbPath);
                        if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
                            System.IO.Directory.CreateDirectory(dir);

                        // Копируем из ресурсов если есть
                        using (var src = await FileSystem.OpenAppPackageFileAsync("prices.db"))
                        using (var dst = System.IO.File.Create(pricesDbPath))
                            await src.CopyToAsync(dst);
                    }
                    catch
                    {
                        // Создаём пустой файл чтобы SQLite не падал
                        System.IO.File.WriteAllBytes(pricesDbPath, new byte[0]);
                    }
                }

                _cache = new ProductCache(pricesDbPath);
                _prices = new PriceService(_cache);

                // ... остальной код без изменений

                _profile = await _storage.LoadProfileAsync();
                if (_profile == null || _profile.Age <= 0)
                {
                    _loading.Hide();
                    StatusLabel.Text = AppTexts.ErrProfile;
                    return;
                }
                _profile.EnsureFamily();

                _loading.Update("Загружаю рецепты...");
                await App.EnsureRecipesAsync();
                var recipes = RecipeRepository.GetAll();

                var pending = PendingPlan.Take();
                if (pending != null && pending.Count > 0)
                {
                    _plan = pending;
                    StatusLabel.Text = "Применён сохранённый план";
                }
                else
                {
                    int days = GetSelectedDays();
                    var cached = TryLoadCachedPlan(days, recipes);
                    if (cached != null)
                    {
                        _plan = cached;
                        StatusLabel.Text = "Меню загружено · " + recipes.Count + " рецептов";
                    }
                    else
                    {
                        _loading.Update("Составляю меню...");
                        var prof = _profile;
                        _plan = await Task.Run(() => _planner.BuildPlanFrom(prof, DateTime.Today, days, recipes));

                        if (_profile.PlannedWeeks != null)
                            foreach (var pw in _profile.PlannedWeeks)
                                WeekHelper.ApplyTo(pw, _plan, recipes);

                        await SaveCachedPlan(days);
                        StatusLabel.Text = "Меню составлено · " + recipes.Count + " рецептов";
                    }
                }

                _loading.Hide();
                _currentDay = 0;
                RenderDaysStrip();
                RenderDay();

                int productCount = _cache?.Count() ?? 0;
                PriceStatusLabel.Text = _prices.StatusText + " | Товаров: " + productCount;

                _ = AutoRefreshPricesAsync();
            }
            catch (Exception ex)
            {
                _loading.Hide();
                StatusLabel.Text = "Ошибка: " + ex.GetType().Name + " - " + ex.Message;
                System.Diagnostics.Debug.WriteLine("InitAsync failed: " + ex);
            }
        }

        private List<DayPlan> TryLoadCachedPlan(int days, List<Recipe> recipes)
        {
            try
            {
                if (string.IsNullOrEmpty(_profile.TodayMenuJson)) return null;
                if (!_profile.TodayMenuDate.HasValue) return null;
                if (_profile.TodayMenuDate.Value.Date != DateTime.Today) return null;

                var stored = Newtonsoft.Json.JsonConvert.DeserializeObject<CachedMenu>(_profile.TodayMenuJson);
                if (stored == null || stored.Days == null || stored.Days.Count == 0) return null;
                if (stored.DaysCount != days) return null;

                var byId = new Dictionary<int, Recipe>();
                foreach (var r in recipes)
                    if (!byId.ContainsKey(r.Id)) byId[r.Id] = r;

                var plan = new List<DayPlan>();
                for (int d = 0; d < stored.Days.Count; d++)
                {
                    var day = new DayPlan { Date = DateTime.Today.AddDays(d) };
                    day.Meals = new List<PlannedMeal>();

                    foreach (var cm in stored.Days[d])
                    {
                        var meal = new PlannedMeal
                        {
                            MealName = cm.Name,
                            TargetCalories = cm.Target,
                            Dishes = new List<MealDish>()
                        };
                        for (int i = 0; i < cm.Ids.Count; i++)
                        {
                            Recipe r;
                            if (!byId.TryGetValue(cm.Ids[i], out r)) continue;
                            double p = i < cm.Portions.Count ? cm.Portions[i] : 1.0;
                            meal.Dishes.Add(new MealDish { Recipe = r, Portion = p });
                        }
                        meal.IsFavorite = meal.Dishes.Any(x => x.Recipe != null &&
                            _profile.FavoriteRecipeIds != null && _profile.FavoriteRecipeIds.Contains(x.Recipe.Id));
                        day.Meals.Add(meal);
                    }
                    plan.Add(day);
                }
                return plan.Count > 0 ? plan : null;
            }
            catch { return null; }
        }

        private async Task SaveCachedPlan(int days)
        {
            try
            {
                if (_plan == null) return;
                var stored = new CachedMenu { DaysCount = days };
                foreach (var day in _plan)
                {
                    var dayList = new List<CachedMeal>();
                    foreach (var meal in day.Meals)
                    {
                        var cm = new CachedMeal
                        {
                            Name = meal.MealName,
                            Target = meal.TargetCalories
                        };
                        foreach (var dish in meal.Dishes)
                        {
                            if (dish.Recipe == null) continue;
                            cm.Ids.Add(dish.Recipe.Id);
                            cm.Portions.Add(dish.Portion);
                        }
                        dayList.Add(cm);
                    }
                    stored.Days.Add(dayList);
                }
                _profile.TodayMenuJson = Newtonsoft.Json.JsonConvert.SerializeObject(stored);
                _profile.TodayMenuDate = DateTime.Today;
                await _storage.SaveProfileAsync(_profile);
            }
            catch { }
        }

        private async Task ClearCache()
        {
            _profile.TodayMenuJson = null;
            _profile.TodayMenuDate = null;
            await _storage.SaveProfileAsync(_profile);
        }

        private async Task AutoRefreshPricesAsync()
        {
            if (_refreshing || _plan == null) return;
            _refreshing = true;
            try
            {
                var ings = _prices.IngredientsOf(_plan, _plan.Count);
                PriceStatusLabel.Text = "Продуктов в меню: " + ings.Count;

                var progress = new Progress<string>(s => PriceStatusLabel.Text = s);
                bool updated = await _prices.AutoRefreshAsync(ings, progress);

                if (updated) RenderDay();
                PriceStatusLabel.Text = _prices.HasPrices
                    ? _prices.StatusText
                    : "Цен нет · товаров в базе: " + _cache.Count();
            }
            catch (Exception ex)
            {
                PriceStatusLabel.Text = "Ошибка цен: " + ex.Message;
            }
            finally { _refreshing = false; }
        }

        private void RenderDaysStrip()
        {
            DaysStrip.Children.Clear();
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
                btn.Clicked += (s, e) => { _currentDay = idx; RenderDaysStrip(); RenderDay(); };
                DaysStrip.Children.Add(btn);
            }
        }

        private void RenderDay()
        {
            try
            {
                var day = _plan[_currentDay];
                var t = MacroCalculator.CalculateDaily(_profile);

                DayTitleLabel.Text = RussianDates.DayLabel(day.Date);

                var eatenOnDay = CookingHelper.EatenOn(_profile.CookedHistory, day.Date);
                _ring.Update(eatenOnDay.Calories, t.Calories, day.TotalCalories, ThemeHelper.IsDark);

                MacroChips.Children.Clear();
                MacroChips.Children.Add(MealCardBuilder.Chip("Б " + day.TotalProteins.ToString("F0"),
                    ThemeColors.ProteinTextLight, ThemeColors.ProteinTextDark,
                    ThemeColors.ProteinBgLight, ThemeColors.ProteinBgDark));
                MacroChips.Children.Add(MealCardBuilder.Chip("Ж " + day.TotalFats.ToString("F0"),
                    ThemeColors.FatTextLight, ThemeColors.FatTextDark,
                    ThemeColors.FatBgLight, ThemeColors.FatBgDark));
                MacroChips.Children.Add(MealCardBuilder.Chip("У " + day.TotalCarbs.ToString("F0"),
                    ThemeColors.CarbTextLight, ThemeColors.CarbTextDark,
                    ThemeColors.CarbBgLight, ThemeColors.CarbBgDark));

                var dp = _prices.DayPrice(day);
                decimal budget = _profile.Budget != null ? _profile.Budget.GetDailyBudget() : 0;
                int people = _profile.PeopleCount;

                if (budget > 0)
                {
                    DayCostLabel.Text = dp.Text + " / " + budget.ToString("F2") + " р. (" + people + " чел.)";
                    decimal ratio = dp.Cost / budget;
                    if (ratio <= 1.0m) DayCostLabel.TextColor = ThemeHelper.Primary;
                    else if (ratio <= 1.15m) DayCostLabel.TextColor = ThemeHelper.Warning;
                    else DayCostLabel.TextColor = ThemeHelper.Danger;
                }
                else
                {
                    DayCostLabel.Text = dp.Text + (people > 1 ? " (" + people + " чел.)" : "");
                    DayCostLabel.TextColor = ThemeHelper.Primary;
                }

                var pw = _prices.RangePrice(_plan, 7);
                var pm = _prices.RangePrice(_plan, 30);
                string weekMonth = "Неделя " + pw.Cost.ToString("F2") + " · Месяц " + pm.Cost.ToString("F2") + " р.";
                if (budget > 0)
                {
                    decimal weekBudget = budget * 7;
                    decimal monthBudget = budget * 30;
                    if (pw.Cost > weekBudget)
                        weekMonth += "\nНеделя: +" + (pw.Cost - weekBudget).ToString("F2") + " р. сверх бюджета";
                    if (pm.Cost > monthBudget)
                        weekMonth += "\nМесяц: +" + (pm.Cost - monthBudget).ToString("F2") + " р. сверх бюджета";
                }
                RangeCostLabel.Text = weekMonth;

                var cb = BuildCallbacks(day);

                MealsPanel.Children.Clear();
                for (int i = 0; i < day.Meals.Count; i++)
                    MealsPanel.Children.Add(MealCardBuilder.Build(day, i, _profile, _prices, cb));
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private MealCardCallbacks BuildCallbacks(DayPlan day)
        {
            return new MealCardCallbacks
            {
                RebuildMeal = i =>
                {
                    _planner.RebuildMeal(day, i, _profile, RecipeRepository.GetAll());
                    RenderDay();
                    StatusLabel.Text = "Приём пересобран";
                },

                ReplaceDish = async (m, d) =>
                {
                    await ReplaceWithChoice(day, m, d);
                },

                ToggleFavorite = async (m, d) =>
                {
                    var r = day.Meals[m].Dishes[d].Recipe;
                    if (r == null) return;
                    _profile.ToggleFavorite(r.Id);
                    await _storage.SaveProfileAsync(_profile);
                    day.Meals[m].IsFavorite = day.Meals[m].Dishes
                        .Any(x => x.Recipe != null && _profile.IsFavorite(x.Recipe.Id));
                    StatusLabel.Text = _profile.IsFavorite(r.Id)
                        ? "В любимых — подберём похожие"
                        : "Убрано из любимых";
                    RenderDay();
                },

                ToggleCooked = async (m, d) =>
                {
                    var dish = day.Meals[m].Dishes[d];
                    var r = dish.Recipe;
                    if (r == null) return;

                    var existing = CookingHelper.Find(_profile.CookedHistory, r.Id, day.Date);
                    if (existing != null)
                    {
                        int willReturn = existing.Used != null ? existing.Used.Count(u => u.WasEnough) : 0;
                        bool undo = await DisplayAlert("Отменить готовку?",
                            existing.Title + " · " + existing.PortionsText + "\n\n" +
                            (willReturn > 0
                                ? "В кладовку вернётся " + willReturn + " продуктов."
                                : "Продукты не списывались."),
                            "Отменить готовку", "Назад");
                        if (!undo) return;
                        CookingHelper.Undo(existing, _profile.Pantry);
                        _profile.CookedHistory.Remove(existing);
                        await _storage.SaveProfileAsync(_profile);
                        StatusLabel.Text = "Готовка отменена, продукты возвращены";
                        RenderDay();
                        return;
                    }

                    var cookResult = await CookDialog.AskFullAsync(this, r, _profile.Pantry, dish.Portion);
                    if (cookResult.Cancelled || cookResult.TotalPortions <= 0) return;

                    var record = CookingHelper.Cook(r, cookResult.TotalPortions, _profile.Pantry);

                    if (cookResult.StoredPortions > 0)
                    {
                        double ratio = cookResult.EatenNow / cookResult.TotalPortions;
                        record.Portions = cookResult.EatenNow;
                        record.Calories *= ratio;
                        record.Proteins *= ratio;
                        record.Fats *= ratio;
                        record.Carbs *= ratio;

                        var leftover = LeftoverHelper.Create(record, r, cookResult.StoredPortions, cookResult.StorePlace);
                        _profile.Leftovers.Add(leftover);
                    }

                    if (day.Date != DateTime.Today)
                        record.CookedAt = day.Date.AddHours(DateTime.Now.Hour).AddMinutes(DateTime.Now.Minute);

                    _profile.CookedHistory.Add(record);
                    await _storage.SaveProfileAsync(_profile);

                    int notEnough = record.Used.Count(u => !u.WasEnough);
                    string msg = "Приготовлено " + cookResult.TotalPortions.ToString("0.##") + " пор.";
                    if (cookResult.StoredPortions > 0)
                        msg += " · отложено " + cookResult.StoredPortions.ToString("0.##") +
                               (cookResult.StorePlace == StoragePlace.Freezer ? " (морозилка)" : " (холодильник)");
                    if (notEnough > 0)
                        msg += " · " + notEnough + " ингр. не хватило";
                    StatusLabel.Text = msg;
                    RenderDay();
                },

                OpenRecipe = async (m, d) =>
                {
                    var dish = day.Meals[m].Dishes[d];
                    var r = dish.Recipe;
                    if (r == null) return;

                    const string CookBtn = "Режим готовки";
                    const string InfoBtn = "Ингредиенты и технология";

                    string action = await DisplayActionSheet(r.Title, "Отмена", null, CookBtn, InfoBtn);

                    if (action == CookBtn)
                    {
                        var cookPage = new CookModePage(r, dish.Portion, _profile);
                        cookPage.CookingCompleted += async (portions) =>
                        {
                            var record = CookingHelper.Cook(r, portions, _profile.Pantry);
                            _profile.CookedHistory.Add(record);
                            await _storage.SaveProfileAsync(_profile);
                            StatusLabel.Text = "Приготовлено " + portions.ToString("0.##") + " пор.";
                            RenderDay();
                        };
                        await Navigation.PushModalAsync(cookPage);
                    }
                    else if (action == InfoBtn)
                    {
                        string ings = r.Ingredients != null
                            ? string.Join("\n", r.Ingredients.Select(x =>
                                "• " + IngredientNormalizer.DisplayName(x.ProductName) + " — " +
                                (x.AmountGrams * dish.Portion).ToString("F0") + " г"))
                            : "Ингредиенты не указаны";
                        string tech = string.IsNullOrWhiteSpace(r.Instructions) ? "" : "\n\n" + r.Instructions;
                        string note = _profile.GetNote(r.Id);
                        string notePart = string.IsNullOrEmpty(note) ? "" : "\n\nЗаметка: " + note;
                        await DisplayAlert(r.Title, ings + tech + notePart, "Закрыть");
                    }
                },

                ShowPrice = async i =>
                {
                    var meal = day.Meals[i];
                    var p = _prices.MealPrice(meal);
                    var lines = meal.Dishes.Where(x => x.Recipe != null)
                        .Select(x => "• " + x.Recipe.Title + ": " + _prices.DishPrice(x).Text);
                    await DisplayAlert(meal.MealName,
                        p.Text + "\n\n" + string.Join("\n", lines) + "\n\n" + AppTexts.PricesSource,
                        "Закрыть");
                },

                ShowPortions = async (m, d) =>
                {
                    var meal = day.Meals[m];

                    if (d < 0)
                    {
                        var split = PortionSplitter.SplitMeal(meal, _profile);
                        var lines = new List<string>();
                        lines.Add(meal.MealName + " · всего " + split.TotalCalories.ToString("F0") + " ккал");
                        lines.Add("");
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
                        var lines = new List<string>();
                        lines.Add(dish.Recipe.Title);
                        lines.Add("");
                        foreach (var p in parts) lines.Add(p.DetailedLine);

                        double total = 0;
                        foreach (var p in parts) total += p.Portions;
                        lines.Add("");
                        lines.Add("Готовить всего: " + total.ToString("0.##") + " порции");

                        if (dish.Recipe.Ingredients != null && dish.Recipe.Ingredients.Count > 0)
                        {
                            lines.Add("");
                            lines.Add("Продукты на каждого:");
                            foreach (var ing in dish.Recipe.Ingredients)
                            {
                                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                                var bits = new List<string>();
                                foreach (var p in parts)
                                {
                                    double g = ing.AmountGrams * p.Portions;
                                    bits.Add(p.MemberName + " " + g.ToString("F0") + " г");
                                }
                                lines.Add("• " + IngredientNormalizer.DisplayName(ing.ProductName) +
                                    ": " + string.Join(", ", bits));
                            }
                        }
                        await DisplayAlert("Порции по людям", string.Join("\n", lines), "Закрыть");
                    }
                },

                ShowDishMenu = async (m, d) =>
                {
                    await DishActions.ShowAsync(this, day, m, d, _profile, _planner, _storage, RenderDay);
                }
            };
        }

        private void OnPeriodChanged(object sender, EventArgs e)
        {
        }

        private async void OnRebuildDayClicked(object sender, EventArgs e)
        {
            try
            {
                _loading.Show("Пересобираю день...");
                await ClearCache();

                await App.EnsureRecipesAsync();
                var recipes = RecipeRepository.GetAll();
                var prof = _profile;
                _plan = await Task.Run(() => _planner.BuildPlanFrom(prof, DateTime.Today, 1, recipes));

                if (_profile.PlannedWeeks != null)
                    foreach (var pw in _profile.PlannedWeeks)
                        WeekHelper.ApplyTo(pw, _plan, recipes);

                await SaveCachedPlan(1);

                _loading.Hide();
                _currentDay = 0;
                RenderDaysStrip();
                RenderDay();
                StatusLabel.Text = "День пересобран";
                _ = AutoRefreshPricesAsync();
            }
            catch (Exception ex)
            {
                _loading.Hide();
                StatusLabel.Text = AppTexts.HumanError(ex);
            }
        }

        // Замена блюда: сравнение по константам, а не по эмодзи
        private async Task ReplaceWithChoice(DayPlan day, int mealIndex, int dishIndex)
        {
            var dish = day.Meals[mealIndex].Dishes[dishIndex];
            if (dish.Recipe == null) return;

            const string AutoBtn = "Автоматически";
            const string ListBtn = "Выбрать из списка";

            string action = await DisplayActionSheet(
                "Заменить: " + dish.Recipe.Title,
                "Отмена", null, AutoBtn, ListBtn);

            if (action == null || action == "Отмена") return;

            if (action == AutoBtn)
            {
                var oldDish = new MealDish { Recipe = dish.Recipe, Portion = dish.Portion };
                bool ok = _planner.ReplaceDish(day, mealIndex, dishIndex, _profile, RecipeRepository.GetAll());
                if (!ok)
                {
                    StatusLabel.Text = AppTexts.ErrNoRecipes;
                    return;
                }
                RenderDay();

                bool keep = await DisplayAlert("Блюдо заменено",
                    "Было: " + oldDish.Recipe.Title + "\nСтало: " +
                    day.Meals[mealIndex].Dishes[dishIndex].Recipe.Title,
                    "Оставить", "Вернуть прежнее");
                if (!keep)
                {
                    day.Meals[mealIndex].Dishes[dishIndex] = oldDish;
                    RenderDay();
                }
            }
            else if (action == ListBtn)
            {
                await DishPicker.PickAsync(this, day, mealIndex, dishIndex,
                    _profile, _planner, _storage, RenderDay);
            }
        }

        public class CachedMeal
        {
            public string Name { get; set; }
            public double Target { get; set; }
            public List<int> Ids { get; set; } = new List<int>();
            public List<double> Portions { get; set; } = new List<double>();
        }

        public class CachedMenu
        {
            public int DaysCount { get; set; }
            public List<List<CachedMeal>> Days { get; set; } = new List<List<CachedMeal>>();
        }
    }
}