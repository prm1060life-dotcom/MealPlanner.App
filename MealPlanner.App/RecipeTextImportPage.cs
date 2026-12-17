using System;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public class RecipeTextImportPage : ContentPage
    {
        private readonly Action<Recipe> _onDone;
        private readonly Editor _text = new Editor
        {
            HeightRequest = 220,
            FontSize = 13,
            Placeholder = "Вставь текст рецепта...\n\nПример:\nОмлет с сыром\nИнгредиенты:\nЯйца — 3 шт\nМолоко — 100 мл\nСыр — 50 г\nПриготовление:\n1. Взбить яйца с молоком.\n2. Вылить на сковороду, посыпать сыром."
        };
        private readonly VerticalStackLayout _preview = new VerticalStackLayout { Spacing = 4 };
        private readonly Button _openBtn = new Button
        {
            Text = "✏️ Открыть в редакторе",
            FontSize = 15,
            BackgroundColor = ThemeHelper.Primary,
            TextColor = Colors.White,
            CornerRadius = 12,
            IsEnabled = false
        };
        private Recipe _parsed;

        public RecipeTextImportPage(Action<Recipe> onDone)
        {
            _onDone = onDone;
            Title = "Рецепт из текста";

            var clip = new Button { Text = "📋 Вставить из буфера", FontSize = 13, BackgroundColor = ThemeHelper.SurfaceAlt, TextColor = ThemeHelper.Text, CornerRadius = 10 };
            clip.Clicked += OnClipboardClicked;
            var parse = new Button { Text = "🔍 Разобрать текст", FontSize = 14, BackgroundColor = ThemeHelper.SurfaceAlt, TextColor = ThemeHelper.Text, CornerRadius = 10 };
            parse.Clicked += OnParseClicked;
            _openBtn.Clicked += OnOpenClicked;

            var root = new VerticalStackLayout { Padding = new Thickness(14), Spacing = 10 };
            root.Children.Add(new Label { Text = "Вставь рецепт из сайта или заметок — приложение само разберёт название, ингредиенты и шаги.", FontSize = 12, TextColor = ThemeHelper.TextMuted });
            root.Children.Add(_text);
            root.Children.Add(clip);
            root.Children.Add(parse);
            root.Children.Add(_preview);
            root.Children.Add(_openBtn);
            Content = new ScrollView { Content = root };
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            AndroidThemeFix.ApplyToAll(this);
        }

        private async void OnClipboardClicked(object sender, EventArgs e)
        {
            try
            {
                string t = await Clipboard.Default.GetTextAsync();
                if (!string.IsNullOrWhiteSpace(t)) _text.Text = t;
            }
            catch { }
        }

        private void OnParseClicked(object sender, EventArgs e)
        {
            _preview.Children.Clear();
            _parsed = RecipeTextParser.Parse(_text.Text);
            _openBtn.IsEnabled = _parsed.Ingredients.Count > 0;

            _preview.Children.Add(new Label { Text = "Название: " + _parsed.Title, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text });
            _preview.Children.Add(new Label { Text = "Порций: " + _parsed.Portions + " · время: " + _parsed.CookTimeMinutes + " мин · ингредиентов: " + _parsed.Ingredients.Count, FontSize = 12, TextColor = ThemeHelper.TextMuted });

            if (_parsed.Ingredients.Count == 0)
            {
                _preview.Children.Add(new Label { Text = "⚠️ Ингредиенты не найдены. Формат: «Продукт — 100 г» или «Продукт 2 шт».", FontSize = 12, TextColor = ThemeHelper.Danger });
                return;
            }

            foreach (var ing in _parsed.Ingredients)
            {
                string opt = ing.IsOptional ? " (по вкусу)" : "";
                _preview.Children.Add(new Label { Text = "• " + ing.ProductName + " — " + ing.AmountGrams.ToString("0.#") + " г" + opt, FontSize = 13, TextColor = ThemeHelper.Text });
            }
            if (_parsed.Instructions.Length > 0)
                _preview.Children.Add(new Label { Text = "Шагов: " + _parsed.Instructions.Split('\n').Length, FontSize = 12, TextColor = ThemeHelper.TextMuted });
        }

        private async void OnOpenClicked(object sender, EventArgs e)
        {
            if (_parsed == null) return;
            if (_onDone != null) _onDone(_parsed);
            await Navigation.PopAsync();
        }
    }
}