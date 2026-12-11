using System;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using MealPlanner.App.Services; // ВАЖНО: для ThemeHelper

namespace MealPlanner.App.Controls
{
    public class LoadingOverlay : Grid
    {
        private readonly ActivityIndicator _spinner;
        private readonly Label _label;
        private readonly Border _card;
        private int _token;

        public LoadingOverlay()
        {
            // Полупрозрачный фон
            BackgroundColor = Color.FromArgb("#88000000");

            // Скрыт по умолчанию
            IsVisible = false;

            // НЕ блокирует нажатия (прозрачен для ввода)
            CascadeInputTransparent = true;
            InputTransparent = true;

            _spinner = new ActivityIndicator
            {
                IsRunning = false,
                Color = ThemeHelper.Primary,
                WidthRequest = 40,
                HeightRequest = 40,
                HorizontalOptions = LayoutOptions.Center
            };

            _label = new Label
            {
                Text = "Загрузка...",
                FontSize = 14,
                TextColor = ThemeHelper.Text,
                HorizontalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center
            };

            var stack = new VerticalStackLayout
            {
                Spacing = 10,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Children = { _spinner, _label }
            };

            _card = new Border
            {
                BackgroundColor = ThemeHelper.Surface,
                StrokeThickness = 0,
                Padding = new Thickness(24, 20),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                Content = stack,
                InputTransparent = true
            };

            Children.Add(_card);
        }

        public void Show(string message)
        {
            _label.Text = string.IsNullOrEmpty(message) ? "Загрузка..." : message;
            _spinner.IsRunning = true;
            IsVisible = true;

            // Автоскрытие через 12 секунд (защита от зависания)
            int my = ++_token;
            Dispatcher.StartTimer(TimeSpan.FromSeconds(12), () =>
            {
                if (IsVisible && _token == my) Hide();
                return false;
            });
        }

        public void Update(string message)
        {
            if (!IsVisible) return;
            _label.Text = message;
        }

        public void Hide()
        {
            _token++;
            _spinner.IsRunning = false;
            IsVisible = false;
        }
    }
}