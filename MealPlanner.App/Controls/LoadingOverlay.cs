using MealPlanner.App.Services;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using System;
using static AndroidX.ConstraintLayout.Core.Dsl.OnSwipe;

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
            BackgroundColor = Color.FromArgb("#88000000");
            IsVisible = false;

            // ГЛАВНОЕ: НЕ перехватываем нажатия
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
            _label.TextColor = ThemeHelper.Text;
            _card.BackgroundColor = ThemeHelper.Surface;
            _spinner.IsRunning = true;
            IsVisible = true;

            Diag.Log("overlay.Show: " + message);

            // АВТОСКРЫТИЕ через 12 секунд
            int my = ++_token;
            Dispatcher.StartTimer(TimeSpan.FromSeconds(12), () =>
            {
                if (IsVisible && _token == my)
                {
                    Diag.Log("overlay AUTO-HIDE (timeout)");
                    Hide();
                }
                return false;
            });
        }

        public void Update(string message)
        {
            if (!IsVisible) return;
            _label.Text = message;
            Diag.Log("overlay.Update: " + message);
        }

        public void Hide()
        {
            _token++;
            _spinner.IsRunning = false;
            IsVisible = false;
            Diag.Log("overlay.Hide");
        }
    }
}