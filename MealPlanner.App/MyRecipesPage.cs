using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;
using NutritionTable = MealPlanner.Core.NutritionTable;

namespace MealPlanner.App
{
    public class MyRecipesPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;

        private readonly Label _status = new Label { FontSize = 12, TextColor = ThemeHelper.TextMuted };
        private readonly VerticalStackLayout _listPanel = new VerticalStackLayout { Spacing = 8 };
        private readonly ScrollView _listView;
        private readonly ScrollView _editorView;

        private readonly Entry _title = new Entry { Placeholder = "Название блюда", FontSize = 16 };
        private readonly Entry _portions = new Entry { Placeholder = "Порций", Keyboard = Keyboard.Numeric, FontSize = 14, Text = "2" };
        private readonly Entry _time = new Entry { Placeholder = "Время, мин", Keyboard = Keyboard.Numeric, FontSize = 14, Text = "20" };
        private readonly Entry _image = new Entry { Placeholder = "Ссылка на фото (необязательно)", FontSize = 12 };
        private readonly VerticalStackLayout _ingPanel = new VerticalStackLayout { Spacing = 6 };
        private readonly Editor _steps = new Editor
        {
            Placeholder = "Шаги приготовления. Можно оставить пустым — соберём автоматически по ингредиентам.",
            HeightRequest = 160,
            FontSize = 13
        };
        private readonly Label _kbju = new Label { FontSize = 13, TextColor = ThemeHelper.TextMuted };
        private Recipe _editing;

        private class IngRow
        {
            public Entry Name;
            public Entry Grams;
            public CheckBox Opt;
            public Grid Row;
        }
        private readonly List<IngRow> _rows = new List<IngRow>();

        public MyRecipesPage(ProfileStorage storage)
        {
            _storage = storage;
            _listView = BuildListView();
            _editorView = BuildEditorView();
            _editorView.IsVisible = false;

            var root = new Grid();
            root.Children.Add(_listView);
            root.Children.Add(_editorView);
            Content = root;
        }

        private ScrollView BuildListView()
        {
            var top = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) } };
            var burger = new Button { Text = "☰", FontSize = 20, BackgroundColor = Colors.Transparent, TextColor = ThemeHelper.Text };
            burger.Clicked += (s, e) => RootPage.ShowMenu();
            var title = new Label { Text = "Мои рецепты", FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text, VerticalOptions = LayoutOptions.Center };
            Grid.SetColumn(title, 1);
            top.Children.Add(burger);
            top.Children.Add(title);

            var add = new Button { Text = "➕ Новый рецепт", FontSize = 15, BackgroundColor = ThemeHelper.Primary, TextColor = Colors.White, CornerRadius = 12 };
            add.Clicked += (s, e) => ShowEditor(null);

            var root = new VerticalStackLayout { Padding = new Thickness(14), Spacing = 10 };
            root.Children.Add(top);
            root.Children.Add(new Label { Text = "Свои блюда участвуют в меню и списке покупок наравне со встроенными.", FontSize = 12, TextColor = ThemeHelper.TextMuted });
            root.Children.Add(add);
            root.Children.Add(_status);
            root.Children.Add(_listPanel);
            return new ScrollView { Content = root };
        }

        private ScrollView BuildEditorView()
        {
            var back = new Button { Text = "← Назад", FontSize = 14, BackgroundColor = Colors.Transparent, TextColor = ThemeHelper.Text };
            back.Clicked += (s, e) => ShowList();

            var head = new Label { Text = "Редактор рецепта", FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text };

            var pt = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }, ColumnSpacing = 8 };
            pt.Children.Add(_portions);
            Grid.SetColumn(_time, 1);
            pt.Children.Add(_time);

            var addIng = new Button { Text = "＋ ингредиент", FontSize = 13, BackgroundColor = ThemeHelper.SurfaceAlt, TextColor = ThemeHelper.Text, CornerRadius = 10 };
            addIng.Clicked += (s, e) => AddRow("", 0, false);

            var calc = new Button { Text = "🧮 Рассчитать КБЖУ", FontSize = 14, BackgroundColor = ThemeHelper.SurfaceAlt, TextColor = ThemeHelper.Text, CornerRadius = 10 };
            calc.Clicked += OnCalcClicked;

            var save = new Button { Text = "💾 Сохранить рецепт", FontSize = 15, BackgroundColor = ThemeHelper.Primary, TextColor = Colors.White, CornerRadius = 12 };
            save.Clicked += OnSaveClicked;

            var root = new VerticalStackLayout { Padding = new Thickness(14), Spacing = 10 };
            root.Children.Add(back);
            root.Children.Add(head);
            root.Children.Add(_title);
            root.Children.Add(pt);
            root.Children.Add(_image);
            root.Children.Add(new Label { Text = "Ингредиенты (на весь рецепт):", FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text });
            root.Children.Add(_ingPanel);
            root.Children.Add(addIng);
            root.Children.Add(new Label { Text = "Приготовление:", FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text });
            root.Children.Add(_steps);
            root.Children.Add(calc);
            root.Children.Add(_kbju);
            root.Children.Add(save);
            return new ScrollView { Content = root };
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            AndroidThemeFix.ApplyToAll(this);
            _profile = await _storage.LoadProfileAsync();
            if (_profile != null) _profile.EnsureFamily();
            RenderList();
        }

        private void ShowList()
        {
            _editorView.IsVisible = false;
            _listView.IsVisible = true;
            RenderList();
        }

        private void RenderList()
        {
            _listPanel.Children.Clear();
            if (_profile == null || _profile.Age <= 0)
            {
                _status.Text = "Сначала заполни профиль.";
                return;
            }
            var list = _profile.CustomRecipes ?? new List<Recipe>();
            _status.Text = "Своих рецептов: " + list.Count;
            if (list.Count == 0)
            {
                _listPanel.Children.Add(new Label { Text = "Пока пусто. Нажми «Новый рецепт».", FontSize = 13, TextColor = ThemeHelper.TextMuted });
                return;
            }

            foreach (var r in list.OrderByDescending(x => x.Id))
            {
                var recipe = r;
                var card = new Border
                {
                    BackgroundColor = ThemeHelper.SurfaceAlt,
                    StrokeThickness = 0,
                    Padding = new Thickness(14, 12),
                    StrokeShape = new RoundRectangle { CornerRadius = 14 }
                };
                var v = new VerticalStackLayout { Spacing = 4 };
                v.Children.Add(new Label { Text = recipe.Title, FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text });
                v.Children.Add(new Label
                {
                    Text = recipe.Calories.ToString("F0") + " ккал/порция · " +
                           recipe.Ingredients.Count + " ингр. · " +
                           recipe.CookTimeMinutes + " мин · " + recipe.Portions + " порц.",
                    FontSize = 12,
                    TextColor = ThemeHelper.TextMuted
                });
                var row = new HorizontalStackLayout { Spacing = 8 };
                var edit = new Button { Text = "✏️ Изменить", FontSize = 13, Padding = new Thickness(12, 4), BackgroundColor = ThemeHelper.Primary, TextColor = Colors.White, CornerRadius = 10 };
                edit.Clicked += (s, e) => ShowEditor(recipe);
                var del = new Button { Text = "🗑", FontSize = 13, Padding = new Thickness(12, 4), BackgroundColor = Colors.Transparent, TextColor = ThemeHelper.TextMuted };
                del.Clicked += async (s, e) => await DeleteAsync(recipe);
                row.Children.Add(edit);
                row.Children.Add(del);
                v.Children.Add(row);
                card.Content = v;
                _listPanel.Children.Add(card);
            }
        }

        private void ShowEditor(Recipe r)
        {
            _editing = r;
            _title.Text = r != null ? r.Title : "";
            _portions.Text = r != null ? r.Portions.ToString() : "2";
            _time.Text = r != null ? r.CookTimeMinutes.ToString() : "20";
            _image.Text = r != null ? r.ImageUrl : "";
            _steps.Text = r != null ? r.Instructions : "";
            _kbju.Text = "";

            foreach (var row in _rows) _ingPanel.Children.Remove(row.Row);
            _rows.Clear();

            if (r != null && r.Ingredients.Count > 0)
                foreach (var ing in r.Ingredients)
                    AddRow(ing.ProductName, ing.AmountGrams, ing.IsOptional);
            else
                AddRow("", 0, false);

            _listView.IsVisible = false;
            _editorView.IsVisible = true;
        }

        private void AddRow(string name, double grams, bool optional)
        {
            var row = new IngRow
            {
                Name = new Entry { Placeholder = "Продукт (например: творог)", Text = name, FontSize = 14 },
                Grams = new Entry { Placeholder = "г", Keyboard = Keyboard.Numeric, Text = grams > 0 ? grams.ToString("0.##") : "", FontSize = 14 },
                Opt = new CheckBox { IsChecked = optional, Color = ThemeHelper.Primary },
                Row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(new GridLength(70)), new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 6 }
            };
            row.Row.Children.Add(row.Name);
            Grid.SetColumn(row.Grams, 1);
            row.Row.Children.Add(row.Grams);
            var optBox = new HorizontalStackLayout { Spacing = 2 };
            optBox.Children.Add(row.Opt);
            optBox.Children.Add(new Label { Text = "опц.", FontSize = 11, TextColor = ThemeHelper.TextMuted, VerticalOptions = LayoutOptions.Center });
            Grid.SetColumn(optBox, 2);
            row.Row.Children.Add(optBox);
            var del = new Button { Text = "✕", FontSize = 13, BackgroundColor = Colors.Transparent, TextColor = ThemeHelper.TextMuted };
            del.Clicked += (s, e) => { _ingPanel.Children.Remove(row.Row); _rows.Remove(row); };
            Grid.SetColumn(del, 3);
            row.Row.Children.Add(del);

            _rows.Add(row);
            _ingPanel.Children.Add(row.Row);
        }

        private static double ParseD(string s)
        {
            double v;
            double.TryParse((s ?? "").Trim().Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out v);
            return v;
        }

        private double[] Totals(out int unknown)
        {
            unknown = 0;
            var t = new double[4];
            foreach (var row in _rows)
            {
                string name = (row.Name.Text ?? "").Trim();
                double g = ParseD(row.Grams.Text);
                if (name.Length == 0 || g <= 0) continue;
                var per100 = NutritionTable.Per100(name);
                if (per100 == null) { unknown++; continue; }
                for (int i = 0; i < 4; i++) t[i] += per100[i] * g / 100.0;
            }
            return t;
        }

        private void OnCalcClicked(object sender, EventArgs e)
        {
            int unknown;
            var t = Totals(out unknown);
            int portions = Math.Max(1, (int)ParseD(_portions.Text));
            _kbju.Text = "На порцию: " + (t[0] / portions).ToString("F0") + " ккал · Б " +
                (t[1] / portions).ToString("F1") + " · Ж " + (t[2] / portions).ToString("F1") +
                " · У " + (t[3] / portions).ToString("F1");
            if (unknown > 0)
                _kbju.Text += "\n⚠️ " + unknown + " продукт(ов) без данных КБЖУ — расчёт приблизительный.";
        }

        private async void OnSaveClicked(object sender, EventArgs e)
        {
            try
            {
                if (_profile == null) return;
                string title = (_title.Text ?? "").Trim();
                if (title.Length == 0) { await DisplayAlert("Ошибка", "Введи название блюда.", "Ок"); return; }

                var ings = new List<Ingredient>();
                foreach (var row in _rows)
                {
                    string name = (row.Name.Text ?? "").Trim();
                    double g = ParseD(row.Grams.Text);
                    if (name.Length == 0 || g <= 0) continue;
                    ings.Add(new Ingredient { ProductName = name, AmountGrams = g, IsOptional = row.Opt.IsChecked });
                }
                if (ings.Count == 0) { await DisplayAlert("Ошибка", "Добавь хотя бы один ингредиент с граммовкой.", "Ок"); return; }

                int portions = Math.Max(1, (int)ParseD(_portions.Text));
                int time = Math.Max(0, (int)ParseD(_time.Text));
                int unknown;
                var t = Totals(out unknown);

                var r = _editing ?? new Recipe { Id = NextId() };
                r.Title = title;
                r.Portions = portions;
                r.CookTimeMinutes = time;
                r.ImageUrl = (_image.Text ?? "").Trim();
                r.Instructions = (_steps.Text ?? "").Trim();
                r.Ingredients = ings;
                r.Calories = Math.Round(t[0] / portions, 1);
                r.Proteins = Math.Round(t[1] / portions, 1);
                r.Fats = Math.Round(t[2] / portions, 1);
                r.Carbs = Math.Round(t[3] / portions, 1);
                r.ContainsAllergens = BuildAllergens(ings);
                r.SuitableDiets = BuildDiets(ings, r);

                if (r.Instructions.Length == 0) RecipeQuality.Fix(r);

                if (_editing == null) _profile.CustomRecipes.Add(r);
                await _storage.SaveProfileAsync(_profile);
                _status.Text = "✅ Рецепт сохранён";
                ShowList();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "Ок");
            }
        }

        private async Task DeleteAsync(Recipe r)
        {
            bool ok = await DisplayAlert("Удалить рецепт?", r.Title, "Удалить", "Отмена");
            if (!ok) return;
            _profile.CustomRecipes.Remove(r);
            await _storage.SaveProfileAsync(_profile);
            RenderList();
        }

        private int NextId()
        {
            var used = new HashSet<int>();
            foreach (var r in RecipeRepository.GetAll()) used.Add(r.Id);
            int id = 900001;
            while (used.Contains(id)) id++;
            return id;
        }

        private static readonly Dictionary<string, AllergyType[]> AllergenMap =
            new Dictionary<string, AllergyType[]>
        {
            { "молоко", new[] { AllergyType.Milk } },
            { "сливки", new[] { AllergyType.Milk } },
            { "сметана", new[] { AllergyType.Milk } },
            { "кефир", new[] { AllergyType.Milk } },
            { "йогурт", new[] { AllergyType.Milk } },
            { "творог", new[] { AllergyType.Milk } },
            { "сыр", new[] { AllergyType.Milk } },
            { "масло сливочное", new[] { AllergyType.Milk } },
            { "сгущенное молоко", new[] { AllergyType.Milk } },
            { "мука", new[] { AllergyType.Gluten } },
            { "макароны", new[] { AllergyType.Gluten } },
            { "хлеб", new[] { AllergyType.Gluten } },
            { "орехи", new[] { AllergyType.Nuts } },
            { "арахис", new[] { AllergyType.Peanuts } },
            { "яйца", new[] { AllergyType.Eggs } },
            { "рыба", new[] { AllergyType.Fish } },
            { "рыба копченая", new[] { AllergyType.Fish } },
            { "сельдь", new[] { AllergyType.Fish } },
            { "креветки", new[] { AllergyType.Seafood } },
            { "кальмар", new[] { AllergyType.Cephalopod } },
            { "мёд", new[] { AllergyType.Honey } },
            { "лимон", new[] { AllergyType.Citrus } },
            { "апельсин", new[] { AllergyType.Citrus } },
            { "шоколад", new[] { AllergyType.Chocolate } },
            { "какао", new[] { AllergyType.Chocolate } },
            { "помидор", new[] { AllergyType.Tomato } },
            { "томатная паста", new[] { AllergyType.Tomato } },
            { "кетчуп", new[] { AllergyType.Tomato } },
            { "кукурузная крупа", new[] { AllergyType.Corn } },
            { "кукуруза консервированная", new[] { AllergyType.Corn } },
            { "грибы", new[] { AllergyType.Mushrooms } },
            { "чеснок", new[] { AllergyType.Garlic } },
            { "говядина", new[] { AllergyType.RedMeat } },
            { "свинина", new[] { AllergyType.RedMeat } },
            { "баранина", new[] { AllergyType.RedMeat } }
        };

        private static List<AllergyType> BuildAllergens(List<Ingredient> ings)
        {
            var set = new HashSet<AllergyType>();
            foreach (var ing in ings)
            {
                string canon = IngredientNormalizer.Normalize(ing.ProductName);
                AllergyType[] a;
                if (AllergenMap.TryGetValue(canon, out a))
                    foreach (var x in a) set.Add(x);
            }
            return set.ToList();
        }

        private static readonly HashSet<string> MeatCanon = new HashSet<string>
        {
            "куриное филе", "индейка", "говядина", "свинина", "баранина", "фарш", "печень",
            "рыба", "рыба копченая", "сельдь", "креветки", "кальмар"
        };
        private static readonly HashSet<string> DairyCanon = new HashSet<string>
        {
            "молоко", "сливки", "сметана", "кефир", "йогурт", "творог", "сыр", "масло сливочное", "сгущенное молоко"
        };

        private static List<DietType> BuildDiets(List<Ingredient> ings, Recipe r)
        {
            bool meat = false, dairy = false, pork = false, mince = false, eggs = false, honey = false;
            foreach (var ing in ings)
            {
                string c = IngredientNormalizer.Normalize(ing.ProductName);
                if (MeatCanon.Contains(c)) meat = true;
                if (DairyCanon.Contains(c)) dairy = true;
                if (c == "свинина") pork = true;
                if (c == "фарш") mince = true;
                if (c == "яйца") eggs = true;
                if (c == "мёд") honey = true;
            }

            var diets = new List<DietType> { DietType.None };
            if (!meat) diets.Add(DietType.Vegetarian);
            if (!meat && !dairy && !eggs && !honey) diets.Add(DietType.Vegan);
            if (!pork && !mince) diets.Add(DietType.Halal);
            if (!dairy) diets.Add(DietType.LactoseFree);
            if (r.Carbs <= 20) diets.Add(DietType.LowCarb);
            if (r.Proteins >= 25) diets.Add(DietType.HighProtein);
            return diets;
        }
    }
}