using System;
using Microsoft.Maui.Controls;

namespace MealPlanner.App.Controls
{
    public static class LongPressHelper
    {
        // Короткий тап = onTap, удержание 500мс = onLongPress
        public static void Attach(View view, Action onTap, Action onLongPress, int thresholdMs = 500)
        {
            if (view == null) return;

            bool pressed = false;
            bool longFired = false;
            DateTime pressStart = DateTime.MinValue;

            var pointer = new PointerGestureRecognizer();

            pointer.PointerPressed += (s, e) =>
            {
                pressed = true;
                longFired = false;
                pressStart = DateTime.Now;

                Device.StartTimer(TimeSpan.FromMilliseconds(thresholdMs), () =>
                {
                    if (!pressed || longFired) return false;
                    if ((DateTime.Now - pressStart).TotalMilliseconds >= thresholdMs - 60)
                    {
                        longFired = true;
                        if (onLongPress != null) onLongPress();
                    }
                    return false;
                });
            };

            pointer.PointerReleased += (s, e) =>
            {
                bool wasLong = longFired ||
                               (DateTime.Now - pressStart).TotalMilliseconds >= thresholdMs;
                pressed = false;

                if (!wasLong && onTap != null) onTap();
                longFired = false;
            };

            pointer.PointerExited += (s, e) =>
            {
                pressed = false;
                longFired = false;
            };

            view.GestureRecognizers.Add(pointer);
        }
    }
}