using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Newtonsoft.Json;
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
        private bool _updating;
        private List<ShoppingItem> _itemsFlat;
        private Dictionary<string, double> _bought = new Dictionary<string, double>();

        private string BoughtKey
        {
            get { return "shop_bought_" + WeekHelper.CurrentWeekStart.Ticks; }
        }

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
                        BuildItems();
                        RenderList();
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
            AndroidThemeFix.ApplyToAll(this);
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

                var pw = WeekHelper.FindFor(_profile.PlannedWeeks, DateTime.Today);
                if (pw != null) WeekHelper.ApplyTo(pw, _plan, recipes);

                LoadBought();
                BuildItems();
                RenderList();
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
                if (updated) { BuildItems(); RenderList(); }
                StatusLabel.Text = _prices.StatusText;
            }
            catch
            {
                StatusLabel.Text = _prices.HasPrices ? _prices.StatusText : AppTexts.ErrPrices;
            }
            finally { _refreshing = false; }
        }

        private void BuildItems()
        {
            var builder = new ShoppingListBuilder(_cache);
            _itemsFlat = builder.Build(_plan, _profile.Pantry, _profile.UsePantry);
            foreach (var i in _itemsFlat)
            {
                double g;
                if (_bought.TryGetValue(i.Canonical, out g))
                    i.BoughtGrams = Math.Min(g, i.BuyGrams);
                i.IsChecked = i.IsFullyBought;
            }
        }

        private void RenderList()
        {
            if (_itemsFlat == null) return;
            _updating = true;

            bool onlyLeft = OnlyLeftCheck.IsChecked;
            var groups = new List<ShoppingGroup>();

            foreach (var dep in ShoppingDepartments.Order)
            {
                var subset = _itemsFlat.Where(i =>
                    !i.FullyFromPantry && i.Department == dep &&
                    (!onlyLeft || !i.IsFullyBought)).ToList();
                if (subset.Count == 0) continue;
                var g = new ShoppingGroup(dep, ShoppingDepartments.Icon(dep), subset);
                g.Subtotal = Math.Round(subset.Sum(x => x.CostLeft), 2);
                groups.Add(g);
            }

            if (!onlyLeft)
            {
                var pantry = _itemsFlat.Where(i => i.FullyFromPantry).ToList();
                if (pantry.Count > 0)
                    groups.Add(new ShoppingGroup("Есть дома", "🏠", pantry));
            }

            ItemsList.ItemsSource = null;
            ItemsList.ItemsSource = groups;

            decimal total = _itemsFlat.Where(i => !i.FullyFromPantry).Sum(i => i.CostLeft);
            int toBuy = _itemsFlat.Count(i => !i.FullyFromPantry && !i.IsFullyBought);
            int bought = _itemsFlat.Count(i => i.IsFullyBought);
            int fromPantry = _itemsFlat.Count(i => i.FullyFromPantry);

            TotalLabel.Text = "Докупить ~" + total.ToString("F2") + " BYN";
            SubLabel.Text = toBuy + " купить · " + bought + " куплено ✓ · " +
                fromPantry + " дома · на " + _plan.Count + " дн. · " +
                _profile.PeopleCount + " чел.";

            decimal budget = _profile.Budget != null ? _profile.Budget.GetDailyBudget() : 0;
            if (budget > 0 && total > 0)
            {
                decimal periodBudget = budget * _plan.Count;
                if (total > periodBudget * 1.15m)
                    SubLabel.Text += "\n🔴 Перерасход " + (total - periodBudget).ToString("F2") + " р.";
                else if (total > periodBudget)
                    SubLabel.Text += "\n⚠️ Превышение бюджета на " + (total - periodBudget).ToString("F2") + " р.";
            }

            _updating = false;
        }

        private void OnItemCheckedChanged(object sender, CheckedChangedEventArgs e)
        {
            if (_updating) return;
            var cb = sender as CheckBox;
            var item = cb != null ? cb.BindingContext as ShoppingItem : null;
            if (item == null) return;
            item.BoughtGrams = e.Value ? item.BuyGrams : 0;
            SaveBought();
            RenderList();
        }

        private void OnAddPackClicked(object sender, EventArgs e)
        {
            var btn = sender as Button;
            var item = btn != null ? btn.BindingContext as ShoppingItem : null;
            if (item == null || item.Packs <= 0) return;
            double pack = item.BuyGrams / item.Packs;
            item.BoughtGrams = Math.Min(item.BuyGrams, item.BoughtGrams + pack);
            SaveBought();
            RenderList();
        }

        private void OnFilterChanged(object sender, CheckedChangedEventArgs e)
        {
            RenderList();
        }

        private async void OnResetBoughtClicked(object sender, EventArgs e)
        {
            bool ok = await DisplayAlert("Сбросить отметки?",
                "Все отметки купленного будут очищены.", "Сбросить", "Отмена");
            if (!ok) return;
            _bought.Clear();
            Preferences.Default.Remove(BoughtKey);
            if (_itemsFlat != null)
                foreach (var i in _itemsFlat) { i.BoughtGrams = 0; i.IsChecked = false; }
            RenderList();
            StatusLabel.Text = "Отметки сброшены";
        }

        private async void OnShareClicked(object sender, EventArgs e)
        {
            try
            {
                if (_itemsFlat == null) return;
                var sb = new StringBuilder();
                sb.AppendLine("🛒 Список покупок · " + DateTime.Today.ToString("dd.MM.yyyy"));
                decimal total = 0;
                foreach (var dep in ShoppingDepartments.Order)
                {
                    var items = _itemsFlat.Where(i =>
                        !i.FullyFromPantry && !i.IsFullyBought && i.Department == dep).ToList();
                    if (items.Count == 0) continue;
                    sb.AppendLine();
                    sb.AppendLine("— " + dep + " —");
                    foreach (var i in items)
                    {
                        string line = "• " + i.Name + " — " + i.AmountLeftText;
                        if (i.PacksLeft > 0) line += " (×" + i.PacksLeft + " уп.)";
                        if (i.CostLeft > 0) line += " ≈ " + i.CostLeft.ToString("F2") + " р.";
                        sb.AppendLine(line);
                        total += i.CostLeft;
                    }
                }
                if (total > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("Итого ≈ " + total.ToString("F2") + " BYN");
                }
                if (total <= 0 && sb.Length < 60)
                {
                    StatusLabel.Text = "Всё куплено — нечем делиться 🎉";
                    return;
                }
                await Share.Default.RequestAsync(new ShareTextRequest
                {
                    Text = sb.ToString(),
                    Title = "Список покупок MealPlanner"
                });
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void LoadBought()
        {
            _bought = new Dictionary<string, double>();
            try
            {
                string json = Preferences.Default.Get(BoughtKey, "");
                if (!string.IsNullOrEmpty(json))
                {
                    var d = JsonConvert.DeserializeObject<Dictionary<string, double>>(json);
                    if (d != null) _bought = d;
                }
            }
            catch { }
        }

        private void SaveBought()
        {
            if (_itemsFlat == null) return;
            _bought.Clear();
            foreach (var i in _itemsFlat)
                if (i.BoughtGrams > 0.5) _bought[i.Canonical] = i.BoughtGrams;
            Preferences.Default.Set(BoughtKey, JsonConvert.SerializeObject(_bought));
        }

        private async void OnAddToPantryClicked(object sender, EventArgs e)
        {
            if (_itemsFlat == null) return;
            var checkedItems = _itemsFlat.Where(i => i.IsChecked && !i.FullyFromPantry).ToList();
            if (checkedItems.Count == 0)
            {
                await DisplayAlert("Ничего не выбрано",
                    "Отметь галочками товары, которые хочешь добавить в кладовку.", "Понятно");
                return;
            }

            var grouped = checkedItems.GroupBy(i => i.Canonical).ToList();
            int added = 0;
            foreach (var g in grouped)
            {
                var item = g.First();
                double grams = g.Sum(x => x.BuyGrams);

                var existing = _profile.Pantry.FirstOrDefault(p => p.Canonical == item.Canonical);
                if (existing != null)
                {
                    existing.AmountGrams += grams;
                    existing.RemainingGrams = existing.AmountGrams;
                    if (existing.ExpiresAt < DateTime.Today)
                        existing.ExpiresAt = DateTime.Today.AddDays(
                            ShelfLife.DefaultDays(item.Canonical, existing.Place));
                }
                else
                {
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
                        Place = place,
                        ExpiresAt = DateTime.Today.AddDays(ShelfLife.DefaultDays(item.Canonical, place))
                    };
                    _profile.Pantry.Add(newItem);
                }
                added++;
            }

            _profile.UsePantry = true;
            await _storage.SaveProfileAsync(_profile);

            foreach (var i in checkedItems)
            {
                i.BoughtGrams = i.BuyGrams;
                i.IsChecked = false;
            }
            SaveBought();
            RenderList();

            StatusLabel.Text = "✅ Добавлено в кладовку: " + added + " поз.";
            await DisplayAlert("Готово",
                added + " товаров добавлены в кладовку.\nТеперь меню будет учитывать эти продукты.",
                "Отлично");
        }
    }
}