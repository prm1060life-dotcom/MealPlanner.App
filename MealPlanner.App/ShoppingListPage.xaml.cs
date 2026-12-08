using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
                    {
                        SubLabel.Text += "\n🔴 Бюджета не хватит: перерасход " +
                            (total - periodBudget).ToString("F2") + " р. за период";
                    }
                    else if (total > periodBudget)
                    {
                        SubLabel.Text += "\n⚠️ Превышение бюджета на " +
                            (total - periodBudget).ToString("F2") + " р.";
                    }
                }
            }
            catch (Exception ex)
            {
                TotalLabel.Text = "Ошибка";
                SubLabel.Text = AppTexts.HumanError(ex);
            }
        }
    }
}