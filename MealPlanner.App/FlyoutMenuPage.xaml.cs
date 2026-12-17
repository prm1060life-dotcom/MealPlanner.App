using System;
using System.Collections.Generic;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public class FlyoutItemInfo
    {
        public string Key { get; set; }
        public string Icon { get; set; }
        public string Title { get; set; }
        public string Subtitle { get; set; }
    }

    public partial class FlyoutMenuPage : ContentPage
    {
        public event Action<string> ItemSelected;

        private readonly List<FlyoutItemInfo> _items = new List<FlyoutItemInfo>
        {
            new FlyoutItemInfo { Key = "menu",      Icon = "🍽", Title = "Меню",                 Subtitle = "Сегодня, неделя, месяц" },
            new FlyoutItemInfo { Key = "profile",   Icon = "👤", Title = "Мой профиль",          Subtitle = "Данные, семья, аллергии" },
            new FlyoutItemInfo { Key = "planning",  Icon = "🗓", Title = "Планирование недели",  Subtitle = "Меню на неделю вперёд" },
            new FlyoutItemInfo { Key = "history",   Icon = "📜", Title = "История недель",         Subtitle = "Повторить удачное меню" },
            new FlyoutItemInfo { Key = "habits",    Icon = "⚖️", Title = "Вес и вода",           Subtitle = "Дневник привычек" },
            new FlyoutItemInfo { Key = "shopping",  Icon = "🛒", Title = "Список покупок",       Subtitle = "Что докупить и цены" },
            new FlyoutItemInfo { Key = "pantry",    Icon = "🏠", Title = "Мои продукты",         Subtitle = "Что есть дома и сроки" },
            new FlyoutItemInfo { Key = "templates", Icon = "💾", Title = "Шаблоны",              Subtitle = "Сохранённые меню" },
            new FlyoutItemInfo { Key = "myrecipes", Icon = "📖", Title = "Мои рецепты",          Subtitle = "Свои блюда в меню и покупках" },
            new FlyoutItemInfo { Key = "taste",     Icon = "😋", Title = "Мои вкусы",            Subtitle = "Что нравится и как часто" },
            new FlyoutItemInfo { Key = "reminders", Icon = "🔔", Title = "Напоминания",          Subtitle = "Уведомления о продуктах" },
            new FlyoutItemInfo { Key = "support",   Icon = "❤️", Title = "Поддержать разработку", Subtitle = "Реквизиты для перевода" }
        };

        private readonly Dictionary<string, Border> _rows = new Dictionary<string, Border>();
        private string _activeKey = "menu";

        public FlyoutMenuPage()
        {
            InitializeComponent();
            BuildItems();
        }

        private void BuildItems()
        {
            ItemsPanel.Children.Clear();
            _rows.Clear();

            foreach (var item in _items)
            {
                var captured = item;

                var row = new Border
                {
                    StrokeThickness = 0,
                    Padding = new Thickness(12, 10),
                    Margin = new Thickness(0, 0, 0, 2),
                    BackgroundColor = Colors.Transparent,
                    StrokeShape = new RoundRectangle { CornerRadius = 12 },
                    HorizontalOptions = LayoutOptions.Fill
                };

                var grid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition(new GridLength(36)),
                        new ColumnDefinition(GridLength.Star)
                    },
                    ColumnSpacing = 10
                };

                grid.Children.Add(new Label
                {
                    Text = item.Icon,
                    FontSize = 20,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Center
                });

                var text = new VerticalStackLayout
                {
                    Spacing = 0,
                    VerticalOptions = LayoutOptions.Center,
                    HorizontalOptions = LayoutOptions.Start
                };
                text.Children.Add(new Label
                {
                    Text = item.Title,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = ThemeHelper.Text,
                    HorizontalOptions = LayoutOptions.Start
                });
                text.Children.Add(new Label
                {
                    Text = item.Subtitle,
                    FontSize = 11,
                    TextColor = ThemeHelper.TextMuted,
                    HorizontalOptions = LayoutOptions.Start
                });
                Grid.SetColumn(text, 1);
                grid.Children.Add(text);

                row.Content = grid;

                var tap = new TapGestureRecognizer();
                tap.Tapped += (s, e) =>
                {
                    SetActive(captured.Key);
                    if (ItemSelected != null) ItemSelected(captured.Key);
                };
                row.GestureRecognizers.Add(tap);

                _rows[item.Key] = row;
                ItemsPanel.Children.Add(row);
            }

            SetActive(_activeKey);
        }

        public void SetActive(string key)
        {
            _activeKey = key;
            foreach (var kv in _rows)
            {
                bool on = kv.Key == key;
                kv.Value.BackgroundColor = on ? ThemeHelper.SurfaceAlt : Colors.Transparent;
            }
        }

        public void SetSummary(string text)
        {
            UserSummaryLabel.Text = text;
        }

        public void RefreshTheme()
        {
            BuildItems();
        }
    }
}