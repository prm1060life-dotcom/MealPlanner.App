using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public partial class PantryPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;
        private StoragePlace? _filter;

        private static readonly string[] QuickProducts =
        {
            "гречка","рис","макароны","овсяные хлопья","мука","сахар","соль",
            "молоко","творог","сметана","сыр","яйца","масло сливочное",
            "масло подсолнечное","картофель","морковь","лук","капуста",
            "куриное филе","говядина","рыба","томатная паста","хлеб",
            "фасоль консервированная","горошек консервированный","кукуруза консервированная"
        };

        public PantryPage(ProfileStorage storage)
        {
            InitializeComponent();
            _storage = storage;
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
                _profile = await _storage.LoadProfileAsync() ?? new UserProfile();
                if (_profile.Pantry == null) _profile.Pantry = new List<PantryItem>();
                Render();
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void Render()
        {
            SummaryLabel.Text = PantryCoverageCalculator.PantrySummary(_profile);

            var expired = PantryHelper.Expired(_profile.Pantry);
            var soon = PantryHelper.ExpiringSoon(_profile.Pantry, 2);

            if (expired.Count > 0)
                WarningLabel.Text = "⛔ Испорчено: " + expired.Count + " — удали их";
            else if (soon.Count > 0)
                WarningLabel.Text = "⚠️ Скоро испортится: " + soon.Count + " — используй первыми";
            else
                WarningLabel.Text = "";

            ItemsPanel.Children.Clear();

            var groups = new[]
            {
                new { Place = StoragePlace.Fridge, Title = "❄️ Холодильник" },
                new { Place = StoragePlace.Freezer, Title = "🧊 Морозилка" },
                new { Place = StoragePlace.Pantry, Title = "📦 Шкаф" }
            };

            foreach (var g in groups)
            {
                var items = _profile.Pantry
                    .Where(p => p != null && p.Place == g.Place && p.AmountGrams > 0)
                    .OrderBy(p => p.DaysLeft)
                    .ToList();

                if (items.Count == 0) continue;

                ItemsPanel.Children.Add(new Label
                {
                    Text = g.Title + " (" + items.Count + ")",
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    Margin = new Thickness(0, 8, 0, 4)
                });

                foreach (var item in items)
                    ItemsPanel.Children.Add(BuildItemRow(item));
            }

            if (_profile.Pantry.Count(p => p != null && p.AmountGrams > 0) == 0)
            {
                ItemsPanel.Children.Add(new Label
                {
                    Text = "Кладовка пуста. Добавь продукты — меню будет строиться из них.",
                    Style = (Style)Application.Current.Resources["CaptionLabel"],
                    Margin = new Thickness(0, 12)
                });
            }

            RenderLeftovers();
        }

        private Border BuildItemRow(PantryItem item)
        {
            var captured = item;

            var card = new Border
            {
                BackgroundColor = item.IsExpired ? ThemeHelper.SurfaceAlt : ThemeHelper.Surface,
                Stroke = item.IsExpiringSoon ? ThemeHelper.Warning : ThemeHelper.Border,
                StrokeThickness = item.IsExpiringSoon ? 2 : 1,
                Padding = new Thickness(12, 10),
                Margin = new Thickness(0, 0, 0, 6),
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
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
                Text = IngredientNormalizer.DisplayName(item.Name),
                FontSize = 15,
                FontAttributes = FontAttributes.Bold
            });

            string sub = item.AmountText;
            if (!string.IsNullOrEmpty(item.ExpiryText)) sub += " · " + item.ExpiryText;
            info.Children.Add(new Label
            {
                Text = sub,
                FontSize = 11,
                TextColor = item.IsExpired ? ThemeHelper.Danger : ThemeHelper.TextMuted
            });
            grid.Children.Add(info);

            var editBtn = new Button
            {
                Text = "✏️",
                WidthRequest = 36,
                HeightRequest = 36,
                Padding = new Thickness(0),
                CornerRadius = 8,
                FontSize = 14,
                BackgroundColor = ThemeHelper.SurfaceAlt,
                TextColor = ThemeHelper.Text
            };
            editBtn.Clicked += async (s, e) => await EditItem(captured);
            Grid.SetColumn(editBtn, 1);
            grid.Children.Add(editBtn);

            var delBtn = new Button
            {
                Text = "🗑",
                WidthRequest = 36,
                HeightRequest = 36,
                Padding = new Thickness(0),
                CornerRadius = 8,
                FontSize = 14,
                BackgroundColor = ThemeHelper.SurfaceAlt,
                TextColor = ThemeHelper.Danger
            };
            delBtn.Clicked += async (s, e) =>
            {
                bool ok = await DisplayAlert("Удалить?",
                    IngredientNormalizer.DisplayName(captured.Name) + " будет удалён из кладовки.",
                    "Удалить", "Отмена");
                if (!ok) return;
                _profile.Pantry.Remove(captured);
                await _storage.SaveProfileAsync(_profile);
                Render();
                StatusLabel.Text = "Удалено";
            };
            Grid.SetColumn(delBtn, 2);
            grid.Children.Add(delBtn);

            card.Content = grid;
            return card;
        }

        private void RenderLeftovers()
        {
            LeftoversPanel.Children.Clear();
            var fresh = LeftoverHelper.Available(_profile.Leftovers);

            if (fresh.Count == 0)
            {
                LeftoversLabel.IsVisible = false;
                return;
            }

            LeftoversLabel.IsVisible = true;
            LeftoversLabel.Text = "🍲 Готовые остатки (" + fresh.Count + ")";

            foreach (var l in fresh)
            {
                var captured = l;
                var row = new Border
                {
                    BackgroundColor = ThemeHelper.SurfaceAlt,
                    StrokeThickness = 0,
                    Padding = new Thickness(12, 10),
                    Margin = new Thickness(0, 0, 0, 6),
                    StrokeShape = new RoundRectangle { CornerRadius = 10 }
                };

                var grid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    },
                    ColumnSpacing = 6
                };

                var info = new VerticalStackLayout { Spacing = 2 };
                info.Children.Add(new Label { Text = l.Title, FontSize = 14 });
                info.Children.Add(new Label
                {
                    Text = l.Portions.ToString("0.##") + " пор. · " + l.StatusText +
                           " · " + (l.Place == StoragePlace.Freezer ? "🧊" : "❄️"),
                    FontSize = 11,
                    TextColor = ThemeHelper.TextMuted
                });
                grid.Children.Add(info);

                var eatBtn = new Button
                {
                    Text = "Съел",
                    FontSize = 12,
                    HeightRequest = 34,
                    Padding = new Thickness(10, 0),
                    CornerRadius = 8,
                    BackgroundColor = ThemeHelper.Primary,
                    TextColor = Colors.White
                };
                eatBtn.Clicked += async (s, e) => await ConsumeLeftover(captured);
                Grid.SetColumn(eatBtn, 1);
                grid.Children.Add(eatBtn);

                row.Content = grid;
                LeftoversPanel.Children.Add(row);
            }
        }

        private async Task ConsumeLeftover(LeftoverItem item)
        {
            string str = await DisplayPromptAsync("Сколько съел?",
                item.Title + " · осталось " + item.Portions.ToString("0.##") + " пор.",
                initialValue: item.Portions.ToString("0.##"),
                keyboard: Keyboard.Numeric, accept: "OK", cancel: "Отмена");
            if (str == null) return;

            double p;
            if (!double.TryParse(str.Replace(',', '.'), NumberStyles.Any,
                CultureInfo.InvariantCulture, out p) || p <= 0)
            {
                StatusLabel.Text = "⚠️ Укажи количество больше нуля";
                return;
            }
            if (p > item.Portions) p = item.Portions;

            LeftoverHelper.Consume(item, p);
            if (item.Portions <= 0.01) _profile.Leftovers.Remove(item);

            await _storage.SaveProfileAsync(_profile);
            Render();
            StatusLabel.Text = "✅ Учтено: " + p.ToString("0.##") + " пор. · " +
                (item.CaloriesPerPortion * p).ToString("F0") + " ккал";
        }

        // === ДОБАВЛЕНИЕ ПРОДУКТА ===

        private async void OnAddClicked(object sender, EventArgs e)
        {
            try
            {
                string choice = await DisplayActionSheet("Что добавить?", "Отмена", null,
                    "📝 Ввести название вручную",
                    "⚡ Выбрать из списка");

                if (choice == null || choice == "Отмена") return;

                string name;
                if (choice.StartsWith("⚡"))
                {
                    var opts = QuickProducts.Select(p =>
                        char.ToUpper(p[0]) + p.Substring(1)).ToArray();
                    string picked = await DisplayActionSheet("Выбери продукт", "Отмена", null, opts);
                    if (picked == null || picked == "Отмена") return;
                    name = picked;
                }
                else
                {
                    name = await DisplayPromptAsync("Название продукта",
                        "Например: гречка, молоко, куриное филе",
                        accept: "Далее", cancel: "Отмена", maxLength: 60);
                    if (string.IsNullOrWhiteSpace(name)) return;
                    name = name.Trim();
                }

                await AddProductFlow(name);
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async Task AddProductFlow(string rawName)
        {
            string canonical = IngredientNormalizer.Normalize(rawName);
            string displayName = IngredientNormalizer.DisplayName(rawName);

            // === КОЛИЧЕСТВО ===
            string unitChoice = await DisplayActionSheet(
                "Сколько «" + displayName + "»?", "Отмена", null,
                "Граммы (г)", "Килограммы (кг)", "Штуки", "Литры / миллилитры");

            if (unitChoice == null || unitChoice == "Отмена") return;

            string placeholder = "500";
            if (unitChoice.StartsWith("Кило")) placeholder = "1";
            else if (unitChoice.StartsWith("Штук")) placeholder = "5";
            else if (unitChoice.StartsWith("Литры")) placeholder = "1";

            string amountStr = await DisplayPromptAsync("Количество",
                unitChoice + ": сколько?",
                initialValue: placeholder, keyboard: Keyboard.Numeric,
                accept: "Далее", cancel: "Отмена");
            if (amountStr == null) return;

            double amount;
            if (!double.TryParse(amountStr.Replace(',', '.'), NumberStyles.Any,
                CultureInfo.InvariantCulture, out amount) || amount <= 0)
            {
                await DisplayAlert("Ошибка", "Укажи количество больше нуля", "OK");
                return;
            }

            double grams;
            if (unitChoice.StartsWith("Кило")) grams = amount * 1000;
            else if (unitChoice.StartsWith("Штук")) grams = amount * GuessPieceWeight(canonical);
            else if (unitChoice.StartsWith("Литры")) grams = amount * 1000;
            else grams = amount;

            if (grams <= 0 || grams > 1000000)
            {
                await DisplayAlert("Ошибка", "Количество вне допустимого диапазона", "OK");
                return;
            }

            // === МЕСТО ХРАНЕНИЯ ===
            int suggestedDays = ShelfLife.DefaultDays(canonical, StoragePlace.Fridge);
            int pantryDays = ShelfLife.DefaultDays(canonical, StoragePlace.Pantry);

            string placeChoice = await DisplayActionSheet(
                "Где хранить «" + displayName + "»?", "Отмена", null,
                "📦 Шкаф — крупы, консервы (до " + pantryDays + " дн.)",
                "❄️ Холодильник — молочное, мясо, овощи (до " + suggestedDays + " дн.)",
                "🧊 Морозилка — заморозка (до 180 дн.)");

            if (placeChoice == null || placeChoice == "Отмена") return;

            StoragePlace place;
            if (placeChoice.StartsWith("📦")) place = StoragePlace.Pantry;
            else if (placeChoice.StartsWith("❄️")) place = StoragePlace.Fridge;
            else place = StoragePlace.Freezer;

            var item = new PantryItem
            {
                Name = displayName,
                Canonical = canonical,
                AmountGrams = grams,
                RemainingGrams = grams,
                AddedAt = DateTime.Now,
                Place = place
            };

            int days = ShelfLife.DefaultDays(canonical, place);
            item.ExpiresAt = DateTime.Today.AddDays(days);

            // === СРОК ГОДНОСТИ ===
            bool custom = await DisplayAlert("Срок годности",
                "По умолчанию: " + days + " дн.\nГоден до " +
                item.ExpiresAt.Value.ToString("dd.MM.yyyy") + "\n\nИзменить срок?",
                "Изменить", "Оставить");

            if (custom)
            {
                string daysStr = await DisplayPromptAsync("Срок годности",
                    "Через сколько дней испортится?",
                    initialValue: days.ToString(), keyboard: Keyboard.Numeric,
                    accept: "OK", cancel: "Отмена");
                int cd;
                if (daysStr != null && int.TryParse(daysStr, out cd) && cd >= 0 && cd <= 3650)
                    item.ExpiresAt = DateTime.Today.AddDays(cd);
            }

            _profile.Pantry.Add(item);
            _profile.UsePantry = true;
            await _storage.SaveProfileAsync(_profile);
            Render();

            StatusLabel.Text = "✅ " + displayName + " · " + item.AmountText +
                               " · " + item.PlaceIcon + " " + item.PlaceName;
        }

        private static double GuessPieceWeight(string canonical)
        {
            switch (canonical)
            {
                case "яйца": return 55;
                case "картофель": return 120;
                case "морковь": return 100;
                case "лук": return 90;
                case "помидор": return 120;
                case "огурец": return 110;
                case "яблоко": return 180;
                case "банан": return 120;
                case "груша": return 170;
                case "апельсин": return 200;
                case "лимон": return 100;
                case "перец": return 150;
                case "чеснок": return 30;
                case "хлеб": return 400;
                default: return 100;
            }
        }

        // === РЕДАКТИРОВАНИЕ ===

        private async Task EditItem(PantryItem item)
        {
            try
            {
                string action = await DisplayActionSheet(
                    IngredientNormalizer.DisplayName(item.Name) + "\n" +
                    item.AmountText + " · " + item.PlaceName,
                    "Отмена", null,
                    "⚖️ Изменить количество",
                    "📍 Переместить в другое место",
                    "📅 Изменить срок годности");

                if (action == null || action == "Отмена") return;

                if (action.StartsWith("⚖️"))
                {
                    string str = await DisplayPromptAsync("Количество",
                        "Сколько граммов осталось?",
                        initialValue: item.AmountGrams.ToString("F0"),
                        keyboard: Keyboard.Numeric, accept: "OK", cancel: "Отмена");
                    if (str == null) return;
                    double g;
                    if (!double.TryParse(str.Replace(',', '.'), NumberStyles.Any,
                        CultureInfo.InvariantCulture, out g) || g < 0)
                    {
                        StatusLabel.Text = "⚠️ Некорректное количество";
                        return;
                    }
                    if (g <= 0)
                    {
                        _profile.Pantry.Remove(item);
                        StatusLabel.Text = "Продукт удалён (закончился)";
                    }
                    else
                    {
                        item.AmountGrams = g;
                        item.RemainingGrams = g;
                        StatusLabel.Text = "✅ Количество обновлено";
                    }
                }
                else if (action.StartsWith("📍"))
                {
                    string pc = await DisplayActionSheet("Куда переместить?", "Отмена", null,
                        "📦 Шкаф", "❄️ Холодильник", "🧊 Морозилка");
                    if (pc == null || pc == "Отмена") return;

                    StoragePlace newPlace;
                    if (pc.StartsWith("📦")) newPlace = StoragePlace.Pantry;
                    else if (pc.StartsWith("❄️")) newPlace = StoragePlace.Fridge;
                    else newPlace = StoragePlace.Freezer;

                    item.Place = newPlace;
                    int days = ShelfLife.DefaultDays(item.Canonical, newPlace);
                    item.ExpiresAt = DateTime.Today.AddDays(days);
                    StatusLabel.Text = "✅ Перемещено: " + item.PlaceName +
                                       " · срок " + days + " дн.";
                }
                else
                {
                    string str = await DisplayPromptAsync("Срок годности",
                        "Через сколько дней испортится? (от сегодня)",
                        initialValue: Math.Max(0, item.DaysLeft).ToString(),
                        keyboard: Keyboard.Numeric, accept: "OK", cancel: "Отмена");
                    if (str == null) return;
                    int d;
                    if (!int.TryParse(str, out d) || d < 0 || d > 3650)
                    {
                        StatusLabel.Text = "⚠️ От 0 до 3650 дней";
                        return;
                    }
                    item.ExpiresAt = DateTime.Today.AddDays(d);
                    StatusLabel.Text = "✅ Срок обновлён";
                }

                await _storage.SaveProfileAsync(_profile);
                Render();
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async void OnClearExpiredClicked(object sender, EventArgs e)
        {
            var expired = PantryHelper.Expired(_profile.Pantry);
            if (expired.Count == 0)
            {
                StatusLabel.Text = "Испорченных продуктов нет";
                return;
            }

            bool ok = await DisplayAlert("Удалить испорченное?",
                "Будет удалено " + expired.Count + " позиций с истёкшим сроком.",
                "Удалить", "Отмена");
            if (!ok) return;

            foreach (var p in expired) _profile.Pantry.Remove(p);
            await _storage.SaveProfileAsync(_profile);
            Render();
            StatusLabel.Text = "🗑 Удалено: " + expired.Count;
        }

        private async void OnClearAllClicked(object sender, EventArgs e)
        {
            if (_profile.Pantry.Count == 0)
            {
                StatusLabel.Text = "Кладовка уже пуста";
                return;
            }

            bool ok = await DisplayAlert("Очистить кладовку?",
                "Все продукты будут удалены. Меню придётся составлять с закупкой всего.",
                "Очистить", "Отмена");
            if (!ok) return;

            _profile.Pantry.Clear();
            await _storage.SaveProfileAsync(_profile);
            Render();
            StatusLabel.Text = "Кладовка очищена";
        }
    }
}