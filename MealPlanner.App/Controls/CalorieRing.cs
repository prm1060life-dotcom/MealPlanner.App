using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace MealPlanner.App.Controls
{
    public class CalorieRingDrawable : IDrawable
    {
        public double EatenProgress { get; set; }
        public double PlannedProgress { get; set; }
        public Color TrackColor { get; set; } = Color.FromArgb("#DDE5DA");
        public Color FillColor { get; set; } = Color.FromArgb("#2E7D4F");
        public Color PlanMarkColor { get; set; } = Color.FromArgb("#A8BCAF");
        public float Thickness { get; set; } = 8f;
        public bool ShowPlanMark { get; set; } = true;

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float pad = Thickness / 2f + 2f;
            float size = System.Math.Min(dirtyRect.Width, dirtyRect.Height) - pad * 2f;
            if (size <= 0) return;

            float x = (dirtyRect.Width - size) / 2f;
            float y = (dirtyRect.Height - size) / 2f;

            canvas.StrokeLineCap = LineCap.Round;
            canvas.StrokeSize = Thickness;

            // ФОН = не съедено
            canvas.StrokeColor = TrackColor;
            canvas.DrawEllipse(x, y, size, size);

            // ЗАПОЛНЕНИЕ = съедено
            double p = EatenProgress;
            if (p < 0) p = 0;
            if (p > 1) p = 1;

            if (p > 0.002)
            {
                canvas.StrokeColor = FillColor;
                float end = -90f + (float)(360.0 * p);
                canvas.DrawArc(x, y, size, size, -90f, end, true, false);
            }

            // Метка плана
            if (ShowPlanMark && PlannedProgress > 0.01 && PlannedProgress < 0.99)
            {
                double pp = PlannedProgress;
                if (pp > 1) pp = 1;
                float angleDeg = -90f + (float)(360.0 * pp);
                double rad = angleDeg * System.Math.PI / 180.0;
                float cx = x + size / 2f;
                float cy = y + size / 2f;
                float rOuter = size / 2f + Thickness / 2f + 1f;
                float rInner = size / 2f - Thickness / 2f - 1f;

                canvas.StrokeColor = PlanMarkColor;
                canvas.StrokeSize = 2f;
                canvas.StrokeLineCap = LineCap.Butt;
                canvas.DrawLine(
                    cx + (float)(System.Math.Cos(rad) * rInner),
                    cy + (float)(System.Math.Sin(rad) * rInner),
                    cx + (float)(System.Math.Cos(rad) * rOuter),
                    cy + (float)(System.Math.Sin(rad) * rOuter));
            }
        }
    }

    public class CalorieRing : Grid
    {
        private readonly GraphicsView _graphics;
        private readonly CalorieRingDrawable _drawable;
        private readonly Label _value;
        private readonly Label _caption;

        public CalorieRing(double size = 76)
        {
            WidthRequest = size;
            HeightRequest = size;
            HorizontalOptions = LayoutOptions.Start;
            VerticalOptions = LayoutOptions.Center;

            _drawable = new CalorieRingDrawable { Thickness = size < 90 ? 7f : 11f };
            _graphics = new GraphicsView { Drawable = _drawable, WidthRequest = size, HeightRequest = size };

            _value = new Label
            {
                FontSize = size < 90 ? 17 : 25,
                FontAttributes = FontAttributes.Bold,
                HorizontalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center
            };
            _caption = new Label
            {
                FontSize = size < 90 ? 8 : 10,
                HorizontalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center
            };

            var center = new VerticalStackLayout
            {
                Spacing = -2,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Center
            };
            center.Children.Add(_value);
            center.Children.Add(_caption);

            Children.Add(_graphics);
            Children.Add(center);
        }

        public void Update(double eaten, double target, double planned, bool dark)
        {
            double p = target > 0 ? eaten / target : 0;
            _drawable.EatenProgress = p;
            _drawable.PlannedProgress = target > 0 ? planned / target : 0;
            _drawable.ShowPlanMark = planned > 0 && System.Math.Abs(planned - eaten) > 1;

            if (dark)
            {
                // ТЁМНАЯ ТЕМА: фон очень тёмный, заполнение ЯРКОЕ СВЕТЛОЕ
                _drawable.TrackColor = Color.FromArgb("#232B26");   // почти как фон карточки
                _drawable.PlanMarkColor = Color.FromArgb("#6B7C70");

                if (target <= 0) _drawable.FillColor = Color.FromArgb("#5FD08A");
                else if (p > 1.20) _drawable.FillColor = Color.FromArgb("#FF8A80");
                else if (p > 1.05) _drawable.FillColor = Color.FromArgb("#FFC46B");
                else _drawable.FillColor = Color.FromArgb("#7FE8A8");  // яркий светло-зелёный
            }
            else
            {
                // СВЕТЛАЯ ТЕМА: фон светлый, заполнение насыщенное
                _drawable.TrackColor = Color.FromArgb("#E4EAE2");
                _drawable.PlanMarkColor = Color.FromArgb("#A8BCAF");

                if (target <= 0) _drawable.FillColor = Color.FromArgb("#2E7D4F");
                else if (p > 1.20) _drawable.FillColor = Color.FromArgb("#C62828");
                else if (p > 1.05) _drawable.FillColor = Color.FromArgb("#A66200");
                else _drawable.FillColor = Color.FromArgb("#2E7D4F");
            }

            _value.TextColor = Color.FromArgb(dark ? "#EAF5EE" : "#12211A");
            _caption.TextColor = Color.FromArgb(dark ? "#A8BCAF" : "#4F6157");
            _value.Text = eaten.ToString("F0");
            _caption.Text = "из " + target.ToString("F0");
            _graphics.Invalidate();
        }

        public void Update(double current, double target, bool dark)
        {
            Update(current, target, 0, dark);
        }
    }
}