using System;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;

namespace MealPlanner.App.Controls
{
    public class LoadingOverlay : Grid
    {
        private readonly ActivityIndicator _spinner;
        private readonly Label _label;
        private readonly Border _card;

        public LoadingOverlay()
        {
            BackgroundColor = Color.FromArgb("#CC000000");
            IsVisible = false;
            CascadeInputTransparent = false;
            InputTransparent = false;

            _spinner = new ActivityIndicator
            {
                IsRunning = false,
                Color = ThemeHelper.Primary,
                WidthRequest = 44,
                HeightRequest = 44,
                HorizontalOptions = LayoutOptions.Center
            };

            _label = new Label
            {
                Text = "Загрузка...",
                FontSize = 14,
                TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center
            };

            var stack = new VerticalStackLayout
            {
                Spacing = 12,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Children = { _spinner, _label }
            };

            _card = new Border
            {
                BackgroundColor = ThemeHelper.Surface,
                StrokeThickness = 0,
                Padding = new Thickness(28, 24),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                Content = stack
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
        }

        public void Update(string message)
        {
            if (!IsVisible) return;
            _label.Text = message;
        }

        public void Hide()
        {
            _spinner.IsRunning = false;
            IsVisible = false;
        }

        // Обёртка для автоматического скрытия
        public async System.Threading.Tasks.Task RunAsync(string message, Func<System.Threading.Tasks.Task> work)
        {
            Show(message);
            try
            {
                await work();
            }
            finally
            {
                Hide();
            }
        }

        public async System.Threading.Tasks.Task<T> RunAsync<T>(string message,
            Func<System.Threading.Tasks.Task<T>> work)
        {
            Show(message);
            try
            {
                return await work();
            }
            finally
            {
                Hide();
            }
        }
    }
}