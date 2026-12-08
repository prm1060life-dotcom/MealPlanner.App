using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MealPlanner.App.Controls;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;
using MealPlanner.Services;

namespace MealPlanner.App
{
    public partial class MainPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;
        private DayPlan _today;
        private MenuPlanner _planner;
        private ProductCache _cache;
        private PriceService _prices;
        private CalorieRing _ring;
        private bool _refreshing;

        public MainPage(ProfileStorage storage)
        {
            InitializeComponent();
            _storage = storage;
            _planner = new MenuPlanner();
            _ring = new CalorieRing(76);
            RingHost.Content = _ring;

            Application.Current.RequestedThemeChanged += (s, e) => { if (_today != null) Render(); };

            Refresher.Command = new Command(async () =>
            {
                try
                {
                    if (_profile == null || _profile.Age <= 0) return;
                    PriceStatusLabel.Text = "Обновляю цены...";
                    var recipes = RecipeRepository.GetAll();
                    _today = await Task.Run(() => _planner.BuildDay(DateTime.Today, _profile, recipes));
                    ApplyPlannedWeek();
                    Render();

                    if (_today != null)
                    {
                        var ings = _prices.IngredientsOf(_today);
                        await _prices.ForceRefreshAsync(ings,
                            new Progress<string>(s => PriceStatusLabel.Text = s));
                        Render();
                    }
                    PriceStatusLabel.Text = _prices.StatusText;
                    StatusLabel.Text = "✅ Обновлено";
                }
                catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
                finally { Refresher.IsRefreshing = false; }
            });
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            LoadAsync();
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

        private void ApplyPlannedWeek()
        {
            if (_today == null || _profile == null || _profile.PlannedWeeks == null) return;
            var pw = WeekHelper.FindFor(_profile.PlannedWeeks, _today.Date);
            if (pw == null) return;

            var recipes = RecipeRepository.GetAll();
            var single = new List<DayPlan> { _today };
            WeekHelper.ApplyTo(pw, single, recipes);
        }

        private async void LoadAsync()
        {
            try
            {
                
                if (_cache == null)
                {
                    _cache = new ProductCache(System.IO.Path.Combine(FileSystem.AppDataDirectory, "prices.db"));
                    _prices = new PriceService(_cache);
                }

                _profile = await _storage.LoadProfileAsync();
                if (_profile == null || _profile.Age <= 0)
                {
                    HideLoading();
                    DateLabel.Text = "Профиль не заполнен";
                    CostLabel.Text = "";
                    PriceStatusLabel.Text = "";
                    EatenLabel.Text = "";
                    _ring.Update(0, 0, 0, ThemeHelper.IsDark);

                    MealsPanel.Children.Clear();
                    var promptCard = new Border
                    {
                        BackgroundColor = ThemeHelper.Primary,
                        StrokeThickness = 0,
                        Padding = new Thickness(20),
                        Margin = new Thickness(0, 8, 0, 8),
                        HorizontalOptions = LayoutOptions.Fill,
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 }
                    };
                    var promptLayout = new VerticalStackLayout { Spacing = 6 };
                    promptLayout.Children.Add(new Label
                    {
                        Text = "👤 Заполните профиль",
                        FontSize = 18,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Colors.White,
                        HorizontalOptions = LayoutOptions.Start
                    });
                    promptLayout.Children.Add(new Label
                    {
                        Text = "Укажите возраст, вес, рост и цель — приложение рассчитает норму калорий и составит меню с ценами.",
                        FontSize = 13,
                        TextColor = Color.FromArgb("#D8EEDF"),
                        HorizontalOptions = LayoutOptions.Start
                    });
                    promptLayout.Children.Add(new Label
                    {
                        Text = "Нажмите здесь, чтобы начать →",
                        FontSize = 13,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = Colors.White,
                        HorizontalOptions = LayoutOptions.Start,
                        Margin = new Thickness(0, 6, 0, 0)
                    });
                    promptCard.Content = promptLayout;
                    var promptTap = new TapGestureRecognizer();
                    promptTap.Tapped += (s, e) => RootPage.Go("profile");
                    promptCard.GestureRecognizers.Add(promptTap);
                    MealsPanel.Children.Add(promptCard);
                    return;
                }

                _profile.EnsureFamily();

#if ANDROID
                if (MainActivity.OpenPantryRequested)
                {
                    MainActivity.OpenPantryRequested = false;
                    RootPage.Go("pantry");
                    return;
                }
#endif

                ShowLoading("Составляю меню...");
                var recipes = RecipeRepository.GetAll();
                _today = await Task.Run(() => _planner.BuildDay(DateTime.Today, _profile, recipes));
                ApplyPlannedWeek();
                HideLoading();

                Render();
                PriceStatusLabel.Text = _prices.StatusText;
                StatusLabel.Text = "Рецептов в базе: " + recipes.Count;

                await AutoRefreshPricesAsync();

                // Автопланирование недели если дедлайн
                bool autoPlanned = await WeekReminderService.AutoPlanIfNeededAsync(_profile, _storage);
                if (autoPlanned && _profile.PlannedWeeks.Count > 0)
                {
                    var pw = _profile.PlannedWeeks[_profile.PlannedWeeks.Count - 1];
                    WeekReminderService.SendAutoPlannedNotification(pw.RangeText);
                    StatusLabel.Text = "🤖 Неделя " + pw.RangeText + " составлена автоматически";
                }

                // Предлагаем спланировать в выходные
                if (WeekReminderService.ShouldRemind(_profile))
                {
                    bool plan = await DisplayAlert("Спланируй следующую неделю 📅",
                        "Сегодня удобно составить меню на неделю вперёд и купить продукты заранее.\n\n" +
                        "Если не сделаешь сам — приложение составит автоматически в воскресенье вечером.",
                        "Спланировать", "Позже");
                    if (plan)
                    {
                        RootPage.Go("planning");
                        return;
                    }
                }

                // Опрос вкусов при первом создании меню
                if (_profile.Taste != null && !_profile.Taste.SurveyCompleted &&
                    !Preferences.Default.Get("taste_survey_skipped", false))
                {
                    bool start = await DisplayAlert("Расскажи о своих вкусах",
                        "Ответь на 3 коротких вопроса — какие блюда любишь, что не ешь и что хочешь чаще.\n\n" +
                        "Меню станет заметно точнее.",
                        "Пройти опрос", "Позже");

                    if (start)
                        await Navigation.PushAsync(new TasteSurveyPage(_storage));
                    else
                        Preferences.Default.Set("taste_survey_skipped", true);
                }
            }
            catch (Exception ex)
            {
                HideLoading();
                StatusLabel.Text = AppTexts.HumanError(ex);
            }
        }

        private async Task AutoRefreshPricesAsync()
        {
            if (_refreshing || _today == null) return;
            _refreshing = true;
            try
            {
                var ings = _prices.IngredientsOf(_today);
                var progress = new Progress<string>(s => PriceStatusLabel.Text = s);
                bool updated = await _prices.AutoRefreshAsync(ings, progress);
                if (updated) Render();
                PriceStatusLabel.Text = _prices.StatusText;
            }
            catch
            {
                PriceStatusLabel.Text = _prices.HasPrices ? _prices.StatusText : AppTexts.ErrPrices;
            }
            finally { _refreshing = false; }
        }

        private void Render()
        {
            try
            {
                var t = MacroCalculator.CalculateDaily(_profile);
                DateLabel.Text = RussianDates.DayLabel(_today.Date);

                var eatenToday = CookingHelper.EatenOn(_profile.CookedHistory, DateTime.Today);
                _ring.Update(eatenToday.Calories, t.Calories, _today.TotalCalories, ThemeHelper.IsDark);

                MacroChips.Children.Clear();
                MacroChips.Children.Add(MealCardBuilder.Chip("Б " + _today.TotalProteins.ToString("F0"),
                    ThemeColors.ProteinTextLight, ThemeColors.ProteinTextDark,
                    ThemeColors.ProteinBgLight, ThemeColors.ProteinBgDark));
                MacroChips.Children.Add(MealCardBuilder.Chip("Ж " + _today.TotalFats.ToString("F0"),
                    ThemeColors.FatTextLight, ThemeColors.FatTextDark,
                    ThemeColors.FatBgLight, ThemeColors.FatBgDark));
                MacroChips.Children.Add(MealCardBuilder.Chip("У " + _today.TotalCarbs.ToString("F0"),
                    ThemeColors.CarbTextLight, ThemeColors.CarbTextDark,
                    ThemeColors.CarbBgLight, ThemeColors.CarbBgDark));

                var dp = _prices.DayPrice(_today);
                decimal budget = _profile.Budget != null ? _profile.Budget.GetDailyBudget() : 0;
                int people = _profile.PeopleCount;

                if (budget > 0)
                {
                    CostLabel.Text = dp.Text + " / " + budget.ToString("F2") + " р. (" + people + " чел.)";
                    decimal ratio = dp.Cost / budget;
                    if (ratio <= 1.0m)
                    {
                        CostLabel.TextColor = ThemeHelper.Primary;
                    }
                    else if (ratio <= 1.15m)
                    {
                        CostLabel.TextColor = ThemeHelper.Warning;
                        PriceStatusLabel.Text = "⚠️ Бюджет превышен на " + ((ratio - 1) * 100).ToString("F0") +
                            "% — не хватает " + (dp.Cost - budget).ToString("F2") + " р.";
                    }
                    else
                    {
                        CostLabel.TextColor = ThemeHelper.Danger;
                        PriceStatusLabel.Text = "🔴 Бюджета не хватит! Перерасход " +
                            (dp.Cost - budget).ToString("F2") + " р./день на " + people + " чел.";
                    }
                }
                else
                {
                    CostLabel.Text = dp.Text + (people > 1 ? " (" + people + " чел.)" : "");
                    CostLabel.TextColor = ThemeHelper.Primary;
                }

                int cookedCount = _profile.CookedHistory.Count(c => c.CookedAt.Date == DateTime.Today);
                if (eatenToday.Calories > 0)
                {
                    double left = t.Calories - eatenToday.Calories;
                    string leftText = left > 0
                        ? "осталось " + left.ToString("F0") + " ккал"
                        : "перебор " + (-left).ToString("F0") + " ккал";
                    EatenLabel.Text = $"{eatenToday.Calories:F0} ккал · Б {eatenToday.Proteins:F0} · " +
                        $"Ж {eatenToday.Fats:F0} · У {eatenToday.Carbs:F0} · {cookedCount} блюд · {leftText}";
                }
                else
                {
                    EatenLabel.Text = "Отметь приготовленные блюда кнопкой 🍳 — кольцо заполнится";
                }

                var cb = BuildCallbacks();

                MealsPanel.Children.Clear();
                for (int i = 0; i < _today.Meals.Count; i++)
                    MealsPanel.Children.Add(MealCardBuilder.Build(_today, i, _profile, _prices, cb));
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private MealCardCallbacks BuildCallbacks()
        {
            return new MealCardCallbacks
            {
                RebuildMeal = i =>
                {
                    _planner.RebuildMeal(_today, i, _profile, RecipeRepository.GetAll());
                    Render();
                    StatusLabel.Text = "Приём пересобран";
                },

                ReplaceDish = (m, d) =>
                {
                    bool ok = _planner.ReplaceDish(_today, m, d, _profile, RecipeRepository.GetAll());
                    StatusLabel.Text = ok ? "✅ Блюдо заменено" : AppTexts.ErrNoRecipes;
                    Render();
                },

                ToggleFavorite = async (m, d) =>
                {
                    var recipe = _today.Meals[m].Dishes[d].Recipe;
                    if (recipe == null) return;
                    _profile.ToggleFavorite(recipe.Id);
                    await _storage.SaveProfileAsync(_profile);
                    StatusLabel.Text = _profile.IsFavorite(recipe.Id)
                        ? "❤️ В любимых — алгоритм подберёт похожие"
                        : "🤍 Убрано из любимых";
                    Render();
                },

                ToggleCooked = async (m, d) =>
                {
                    var dish = _today.Meals[m].Dishes[d];
                    var r = dish.Recipe;
                    if (r == null) return;

                    var existing = CookingHelper.Find(_profile.CookedHistory, r.Id, DateTime.Today);
                    if (existing != null)
                    {
                        await UndoCooking(existing);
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

                    _profile.CookedHistory.Add(record);
                    await _storage.SaveProfileAsync(_profile);

                    int notEnough = record.Used.Count(u => !u.WasEnough);
                    string msg = "🍳 Приготовлено " + cookResult.TotalPortions.ToString("0.##") + " пор.";
                    if (cookResult.StoredPortions > 0)
                        msg += " · отложено " + cookResult.StoredPortions.ToString("0.##") +
                               (cookResult.StorePlace == StoragePlace.Freezer ? " 🧊" : " ❄️");
                    if (notEnough > 0)
                        msg += " · " + notEnough + " ингр. не хватило";
                    StatusLabel.Text = msg;
                    Render();
                },

                OpenRecipe = async (m, d) =>
                {
                    var dish = _today.Meals[m].Dishes[d];
                    var r = dish.Recipe;
                    if (r == null) return;

                    string action = await DisplayActionSheet(r.Title, "Отмена", null,
                        "👨‍🍳 Режим готовки",
                        "📖 Ингредиенты и технология");

                    if (action == "👨‍🍳 Режим готовки")
                    {
                        var cookPage = new CookModePage(r, dish.Portion, _profile);
                        cookPage.CookingCompleted += async (portions) =>
                        {
                            var record = CookingHelper.Cook(r, portions, _profile.Pantry);
                            _profile.CookedHistory.Add(record);
                            await _storage.SaveProfileAsync(_profile);
                            StatusLabel.Text = "🍳 Приготовлено " + portions.ToString("0.##") + " пор.";
                            Render();
                        };
                        await Navigation.PushModalAsync(cookPage);
                    }
                    else if (action == "📖 Ингредиенты и технология")
                    {
                        string ings = r.Ingredients != null
                            ? string.Join("\n", r.Ingredients.Select(x =>
                                "• " + IngredientNormalizer.DisplayName(x.ProductName) + " — " +
                                (x.AmountGrams * dish.Portion).ToString("F0") + " г"))
                            : "Ингредиенты не указаны";
                        string tech = string.IsNullOrWhiteSpace(r.Instructions) ? "" : "\n\n" + r.Instructions;
                        string note = _profile.GetNote(r.Id);
                        string notePart = string.IsNullOrEmpty(note) ? "" : "\n\n📝 " + note;
                        await DisplayAlert(r.Title, ings + tech + notePart, "Закрыть");
                    }
                },

                ShowPrice = async i =>
                {
                    var meal = _today.Meals[i];
                    var p = _prices.MealPrice(meal);
                    var lines = meal.Dishes.Where(x => x.Recipe != null)
                        .Select(x => "• " + x.Recipe.Title + ": " + _prices.DishPrice(x).Text);
                    await DisplayAlert(meal.MealName,
                        p.Text + "\n\n" + string.Join("\n", lines) + "\n\n" + AppTexts.PricesSource,
                        "Закрыть");
                },

                ShowPortions = async (m, d) =>
                {
                    var meal = _today.Meals[m];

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
                                    bits.Add(p.MemberName + " " + g.ToString("F0") + "г");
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
                    await DishActions.ShowAsync(this, _today, m, d, _profile, _planner, _storage, Render);
                }
            };
        }

        private async void OnHistoryClicked(object sender, EventArgs e)
        {
            try
            {
                if (_profile == null || _profile.CookedHistory == null || _profile.CookedHistory.Count == 0)
                {
                    await DisplayAlert("История готовки",
                        "Пока ничего не приготовлено.\n\nОтмечай блюда кнопкой 🍳 — тогда здесь появится история с возможностью отмены.",
                        "Закрыть");
                    return;
                }

                var recent = _profile.CookedHistory
                    .OrderByDescending(c => c.CookedAt)
                    .Take(15)
                    .ToList();

                var options = new List<string>();
                for (int i = 0; i < recent.Count; i++)
                {
                    var c = recent[i];
                    string title = c.Title.Length > 28 ? c.Title.Substring(0, 28) + "…" : c.Title;
                    options.Add($"{i + 1}. {c.CookedAt:dd.MM HH:mm} · {title} · {c.Portions:0.##} пор.");
                }
                options.Add("🗑 Очистить всю историю");

                string picked = await DisplayActionSheet(
                    $"Приготовлено: {_profile.CookedHistory.Count} записей\nВыбери запись, чтобы посмотреть детали или отменить",
                    "Закрыть", null, options.ToArray());

                if (picked == null || picked == "Закрыть") return;

                if (picked.StartsWith("🗑"))
                {
                    await ClearHistory();
                    return;
                }

                int dotIdx = picked.IndexOf('.');
                if (dotIdx <= 0) return;
                int num;
                if (!int.TryParse(picked.Substring(0, dotIdx), out num)) return;
                int idx = num - 1;
                if (idx < 0 || idx >= recent.Count) return;

                await ShowCookedDetails(recent[idx]);
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async Task ShowCookedDetails(CookedDish record)
        {
            var lines = new List<string>();
            lines.Add($"Приготовлено: {record.CookedAt:dd.MM.yyyy} в {record.CookedAt:HH:mm}");
            lines.Add($"Порций: {record.Portions:0.##}");
            lines.Add($"КБЖУ: {record.Calories:F0} ккал · Б {record.Proteins:F0} · Ж {record.Fats:F0} · У {record.Carbs:F0}");
            lines.Add("");

            if (record.Used != null && record.Used.Count > 0)
            {
                lines.Add("Израсходовано из кладовки:");
                foreach (var u in record.Used) lines.Add("• " + u.Text);

                int returned = record.Used.Count(u => u.WasEnough);
                lines.Add("");
                lines.Add(returned > 0
                    ? $"При отмене вернётся {returned} продуктов в кладовку."
                    : "Продукты не списывались — возвращать нечего.");
            }
            else
            {
                lines.Add("Ингредиенты не указаны.");
            }

            string action = await DisplayActionSheet(
                record.Title + "\n\n" + string.Join("\n", lines),
                "Назад", null,
                "↩️ Отменить готовку (вернуть продукты)");

            if (action != null && action.StartsWith("↩️"))
                await UndoCooking(record);
        }

        private async Task UndoCooking(CookedDish record)
        {
            int willReturn = record.Used != null ? record.Used.Count(u => u.WasEnough) : 0;

            string msg = willReturn > 0
                ? $"{record.Title} · {record.Portions:0.##} пор.\n\n" +
                  $"В кладовку вернётся {willReturn} продуктов.\nЗапись будет удалена из истории."
                : $"{record.Title} · {record.Portions:0.##} пор.\n\n" +
                  "Продукты не списывались (их не было дома).\nЗапись будет удалена из истории.";

            bool confirm = await DisplayAlert("Отменить готовку?", msg, "Отменить готовку", "Назад");
            if (!confirm) return;

            try
            {
                CookingHelper.Undo(record, _profile.Pantry);
                _profile.CookedHistory.Remove(record);
                await _storage.SaveProfileAsync(_profile);

                StatusLabel.Text = willReturn > 0
                    ? $"↩️ Готовка отменена · {willReturn} продуктов возвращено"
                    : "↩️ Запись удалена из истории";
                Render();
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async Task ClearHistory()
        {
            int count = _profile.CookedHistory.Count;
            bool confirm = await DisplayAlert("Очистить историю?",
                $"Будет удалено {count} записей о готовке.\n\n" +
                "⚠️ Продукты НЕ вернутся в кладовку — они уже израсходованы.\n" +
                "Если нужно вернуть продукты, отменяй записи по одной.",
                "Очистить историю", "Отмена");
            if (!confirm) return;

            try
            {
                _profile.CookedHistory.Clear();
                await _storage.SaveProfileAsync(_profile);
                StatusLabel.Text = $"🗑 История очищена ({count} записей)";
                Render();
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void OnProfileClicked(object sender, EventArgs e)
        {
            RootPage.Go("profile");
        }
    }
}