using System;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;

namespace MealPlanner.App
{
    public partial class RootPage : FlyoutPage
    {
        private readonly ProfileStorage _storage;
        private readonly FlyoutMenuPage _menu;
        private ProductCache _cache;
        private string _currentKey = "menu";

        public RootPage(ProfileStorage storage)
        {
            InitializeComponent();
            _storage = storage;

            _menu = new FlyoutMenuPage();
            _menu.ItemSelected += OnMenuItemSelected;
            Flyout = _menu;

            _cache = new ProductCache(System.IO.Path.Combine(FileSystem.AppDataDirectory, "prices.db"));

            Detail = new NavigationPage(new MenuPage(_storage));
            _menu.SetActive("menu");

            Application.Current.RequestedThemeChanged += (s, e) => _menu.RefreshTheme();

            LoadSummaryAsync();
        }

        private async void LoadSummaryAsync()
        {
            try
            {
                var p = await _storage.LoadProfileAsync();
                if (p == null || p.Age <= 0)
                {
                    _menu.SetSummary("Заполни профиль →");
                    return;
                }
                p.EnsureFamily();
                var m = MacroCalculator.CalculateDaily(p);
                _menu.SetSummary(m.Calories.ToString("F0") + " ккал/день · " + p.PeopleText);
            }
            catch { }
        }

        private void OnMenuItemSelected(string key)
        {
            Navigate(key);
        }

        public void Navigate(string key)
        {
            try
            {
                if (key == _currentKey)
                {
                    IsPresented = false;
                    return;
                }

                Page page;
                switch (key)
                {
                    case "shopping":
                        page = new ShoppingListPage(_storage, _cache); break;
                    case "planning":
                        page = new WeekPlanningPage(_storage); break;
                    case "history":
                        page = new WeekHistoryPage(_storage); break;
                    case "habits":
                        page = new HabitsPage(_storage); break;
                    case "pantry":
                        page = new PantryPage(_storage); break;
                    case "profile":
                        page = new ProfilePage(_storage); break;
                    case "reminders":
                        page = new RemindersPage(_storage); break;
                    case "templates":
                        page = new TemplatesPage(_storage); break;
                    case "myrecipes":
                        page = new MyRecipesPage(_storage); break;
                    case "taste":
                        page = new TasteSurveyPage(_storage); break;
                    case "support":
                        page = new SupportPage(_storage); break;
                    case "family":
                        page = new FamilyPage(_storage); break;
                    default:
                        page = new MenuPage(_storage); key = "menu"; break;
                }

                Detail = new NavigationPage(page);
                _currentKey = key;
                _menu.SetActive(key);
                IsPresented = false;

                LoadSummaryAsync();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Navigate error: " + ex.Message);
            }
        }

        public void OpenMenu()
        {
            IsPresented = true;
        }

        public static void Go(string key)
        {
            var root = Application.Current.MainPage as RootPage;
            if (root != null) root.Navigate(key);
        }

        public static void ShowMenu()
        {
            var root = Application.Current.MainPage as RootPage;
            if (root != null) root.OpenMenu();
        }
    }
}