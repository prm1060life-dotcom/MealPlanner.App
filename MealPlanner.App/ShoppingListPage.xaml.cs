using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;
using MealPlanner.Services;

namespace MealPlanner.App
{
    public partial class ShoppingListPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private readonly ProductCache _cache;
        private PriceService _prices;
        private UserProfile _profile;
        private List<DayPlan> _plan;
        private bool _refreshing;
        private List<ShoppingItem> _allItems = new List<ShoppingItem>();

        public ShoppingListPage(ProfileStorage storage, ProductCache cache)
        {
            InitializeComponent();
            _storage = storage;
            _cache = cache;
            _prices = new PriceService(cache);

            Refresher.Command = new Command(async () =>
            {
                try
                {
                    StatusLabel.Text = "Обновляю цены...";
                    if (_plan != null)
                    {
                        var ings = _prices.IngredientsOf(_plan, _plan.Count);
                        await _prices.ForceRefreshAsync(ings,
                            new Progress<string>(s => StatusLabel.Text = s));
                        Render();
                    }
                    StatusLabel.Text = _prices.StatusText;
                }
                catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
                finally { Refresher.IsRefreshing = false; }
            });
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
                _profile = await _storage.LoadProfileAsync();
                if (_profile == null || _profile.Age <= 0)
                {
                    TotalLabel.Text = "Заполни профиль";
                    SubLabel.Text = "Открой меню ☰ → Мой профиль";
                    return;
                }
                if (_profile.Pantry == null) _profile.Pantry = new List<PantryItem>();
                _profile.EnsureFamily();

                var planner = new MenuPlanner();
                var recipes = RecipeRepository.GetAll();
                _plan = await Task.Run(() => planner.BuildPlan(_profile, _profile.Budget, recipes));

                Render();
                StatusLabel.Text = _prices.StatusText;
                await AutoRefreshAsync();
            }
            catch (Exception ex)
            {
                TotalLabel.Text = "Ошибка";
                SubLabel.Text = AppTexts.HumanError(ex);
            }
        }

        private async Task AutoRefreshAsync()
        {
            if (_refreshing || _plan == null) return;
            _refreshing = true;
            try
            {
                var ings = _prices.IngredientsOf(_plan, _plan.Count);
                var progress = new Progress<string>(s => StatusLabel.Text = s);
                bool updated = await _prices.AutoRefreshAsync(ings, progress);
                if (updated) Render();
                StatusLabel.Text = _prices.StatusText;
            }
            catch
            {
                StatusLabel.Text = _prices.HasPrices ? _prices.StatusText : AppTexts.ErrPrices;
            }
            finally { _refreshing = false; }
        }

        private void Render()
        {
            try
            {
                var builder = new ShoppingListBuilder(_cache);
                var groups = builder.BuildGroups(_plan, _profile.Pantry, _profile.UsePantry);

                // Сохраняем плоский список для кнопки "Добавить в кладовку"
                _allItems.Clear();
                foreach (var g in groups) _allItems.AddRange(g);

                ItemsList.ItemsSource = groups;

                decimal total = 0;
                int toBuy = 0, fromPantry = 0, priced = 0;
                foreach (var g in groups)
                {
                    total += g.Subtotal;
                    foreach (var i in g)
                    {
                        if (i.FullyFromPantry) fromPantry++;
                        else
                        {
                            toBuy++;
                            if (i.EstimatedCost > 0) priced++;
                        }
                    }
                }

                int people = _profile.PeopleCount;
                string period = "на " + _plan.Count + " дн.";
                TotalLabel.Text = "Докупить ~" + total.ToString("F2") + " BYN";

                string mode = _profile.UsePantry ? "🏠 с учётом кладовки" : "🛒 купить всё";
                SubLabel.Text = toBuy + " купить (" + priced + " с ценой) · " +
                    fromPantry + " есть дома · " + period + " · " + people + " чел. · " + mode;

                decimal budget = _profile.Budget != null ? _profile.Budget.GetDailyBudget() : 0;
                if (budget > 0 && total > 0)
                {
                    decimal periodBudget = budget * _plan.Count;
                    if (total > periodBudget * 1.15m)
                        SubLabel.Text += "\n🔴 Бюджета не хватит: перерасход " +
                            (total - periodBudget).ToString("F2") + " р.";
                    else if (total > periodBudget)
                        SubLabel.Text += "\n⚠️ Превышение бюджета на " +
                            (total - periodBudget).ToString("F2") + " р.";
                }
            }
            catch (Exception ex)
            {
                TotalLabel.Text = "Ошибка";
                SubLabel.Text = AppTexts.HumanError(ex);
            }
        }

        // === ДОБАВИТЬ В КЛАДОВКУ ===
        private async void OnAddToPantryClicked(object sender, EventArgs e)
        {
            var checkedItems = _allItems.Where(i => i.IsChecked && !i.FullyFromPantry).ToList();
            if (checkedItems.Count == 0)
            {
                await DisplayAlert("Ничего не выбрано",
                    "Отметь галочками товары в списке, которые хочешь добавить в кладовку.",
                    "Понятно");
                return;
            }

            // Группируем по каноническому имени (чтобы не добавлять дубликаты)
            var grouped = checkedItems.GroupBy(i => i.Canonical).ToList();

            int added = 0;
            foreach (var g in grouped)
            {
                var item = g.First();
                double grams = g.Sum(x => x.BuyGrams);

                // Проверяем, есть ли уже в кладовке
                var existing = _profile.Pantry.FirstOrDefault(p => p.Canonical == item.Canonical);
                if (existing != null)
                {
                    existing.AmountGrams += grams;
                    existing.RemainingGrams = existing.AmountGrams;
                    // Обновляем срок если старый истёк
                    if (existing.ExpiresAt < DateTime.Today)
                    {
                        int days = ShelfLife.DefaultDays(item.Canonical, existing.Place);
                        existing.ExpiresAt = DateTime.Today.AddDays(days);
                    }
                }
                else
                {
                    // Новый продукт — спрашиваем место хранения
                    string placeChoice = await DisplayActionSheet(
                        "Где хранить «" + item.Name + "»?",
                        "Холодильник ❄️", "Морозилка 🧊", "Шкаф 📦");

                    StoragePlace place = StoragePlace.Fridge;
                    if (placeChoice != null && placeChoice.Contains("Морозилка")) place = StoragePlace.Freezer;
                    else if (placeChoice != null && placeChoice.Contains("Шкаф")) place = StoragePlace.Pantry;

                    var newItem = new PantryItem
                    {
                        Name = item.Name,
                        Canonical = item.Canonical,
                        AmountGrams = grams,
                        RemainingGrams = grams,
                        AddedAt = DateTime.Now,
                        Place = place
                    };
                    int days = ShelfLife.DefaultDays(item.Canonical, place);
                    newItem.ExpiresAt = DateTime.Today.AddDays(days);
                    _profile.Pantry.Add(newItem);
                }
                added++;
            }

            _profile.UsePantry = true;
            await _storage.SaveProfileAsync(_profile);

            // Сбрасываем галочки
            foreach (var i in _allItems) i.IsChecked = false;
            ItemsList.ItemsSource = null;
            ItemsList.ItemsSource = new ShoppingListBuilder(_cache).BuildGroups(_plan, _profile.Pantry, _profile.UsePantry);

            StatusLabel.Text = "✅ Добавлено в кладовку: " + added + " поз.";
            await DisplayAlert("Готово",
                added + " товаров добавлены в кладовку с нужным весом.\n\n" +
                "Теперь меню будет учитывать эти продукты.",
                "Отлично");
        }
    }
}