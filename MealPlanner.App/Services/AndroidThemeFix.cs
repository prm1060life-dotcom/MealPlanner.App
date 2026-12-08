using MealPlanner.Core;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Platform;
using System;

namespace MealPlanner.App.Services
{
    public static class AndroidThemeFix
    {
        // Вызывается один раз в MauiProgram
        public static void Install()
        {
#if ANDROID
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("MpTheme", (h, v) => ApplyEntry(h));
            Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("MpTheme", (h, v) => ApplyEntry(h));
            Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("MpTheme", (h, v) => ApplyPicker(h));
            Microsoft.Maui.Handlers.DatePickerHandler.Mapper.AppendToMapping("MpTheme", (h, v) => ApplyDate(h));
            Microsoft.Maui.Handlers.TimePickerHandler.Mapper.AppendToMapping("MpTheme", (h, v) => ApplyTime(h));
            Microsoft.Maui.Handlers.SearchBarHandler.Mapper.AppendToMapping("MpTheme", (h, v) => ApplySearch(h));
#endif
        }

        // Перекрасить все поля на экране (при смене темы или появлении страницы)
        public static void ApplyToAll(Page page)
        {
#if ANDROID
            if (page == null) return;
            try { Walk(page); } catch { }
#endif
        }

#if ANDROID
        private static Android.Graphics.Color AColor(string hex)
        {
            return Android.Graphics.Color.ParseColor(hex);
        }

        private static void ApplyEntry(Microsoft.Maui.Handlers.IEntryHandler h)
        {
            try
            {
                bool d = ThemeHelper.IsDark;
                var pv = h.PlatformView;
                if (pv == null) return;
                pv.SetTextColor(AColor(ThemeColors.Text(d)));
                pv.SetHintTextColor(AColor(ThemeColors.TextMuted(d)));
                pv.SetBackgroundColor(AColor(ThemeColors.FieldBg(d)));
                pv.SetPadding(24, 12, 24, 12);
            }
            catch { }
        }

        private static void ApplyEntry(Microsoft.Maui.Handlers.IEditorHandler h)
        {
            try
            {
                bool d = ThemeHelper.IsDark;
                var pv = h.PlatformView;
                if (pv == null) return;
                pv.SetTextColor(AColor(ThemeColors.Text(d)));
                pv.SetHintTextColor(AColor(ThemeColors.TextMuted(d)));
                pv.SetBackgroundColor(AColor(ThemeColors.FieldBg(d)));
            }
            catch { }
        }

        private static void ApplyPicker(Microsoft.Maui.Handlers.IPickerHandler h)
        {
            try
            {
                bool d = ThemeHelper.IsDark;
                var pv = h.PlatformView;
                if (pv == null) return;
                pv.SetTextColor(AColor(ThemeColors.Text(d)));
                pv.SetHintTextColor(AColor(ThemeColors.TextMuted(d)));
                pv.SetBackgroundColor(AColor(ThemeColors.FieldBg(d)));
                pv.SetPadding(24, 12, 24, 12);
            }
            catch { }
        }

        private static void ApplyDate(Microsoft.Maui.Handlers.IDatePickerHandler h)
        {
            try
            {
                bool d = ThemeHelper.IsDark;
                var pv = h.PlatformView;
                if (pv == null) return;
                pv.SetTextColor(AColor(ThemeColors.Text(d)));
                pv.SetBackgroundColor(AColor(ThemeColors.FieldBg(d)));
            }
            catch { }
        }

        private static void ApplyTime(Microsoft.Maui.Handlers.ITimePickerHandler h)
        {
            try
            {
                bool d = ThemeHelper.IsDark;
                var pv = h.PlatformView;
                if (pv == null) return;
                pv.SetTextColor(AColor(ThemeColors.Text(d)));
                pv.SetBackgroundColor(AColor(ThemeColors.FieldBg(d)));
            }
            catch { }
        }

        private static void ApplySearch(Microsoft.Maui.Handlers.ISearchBarHandler h)
        {
            try
            {
                bool d = ThemeHelper.IsDark;
                var pv = h.PlatformView;
                if (pv == null) return;
                var editText = pv.GetChildrenOfType<Android.Widget.EditText>();
                foreach (var et in editText)
                {
                    et.SetTextColor(AColor(ThemeColors.Text(d)));
                    et.SetHintTextColor(AColor(ThemeColors.TextMuted(d)));
                    et.SetBackgroundColor(AColor(ThemeColors.FieldBg(d)));
                }
            }
            catch { }
        }

        // Обход дерева элементов
        private static void Walk(IVisualTreeElement node)
        {
            if (node is Element el && el.Handler != null)
            {
                switch (el)
                {
                    case Entry en:
                        ApplyEntry((Microsoft.Maui.Handlers.IEntryHandler)en.Handler); break;
                    case Editor ed:
                        ApplyEntry((Microsoft.Maui.Handlers.IEditorHandler)ed.Handler); break;
                    case Picker pk:
                        ApplyPicker((Microsoft.Maui.Handlers.IPickerHandler)pk.Handler); break;
                    case DatePicker dp:
                        ApplyDate((Microsoft.Maui.Handlers.IDatePickerHandler)dp.Handler); break;
                    case TimePicker tp:
                        ApplyTime((Microsoft.Maui.Handlers.ITimePickerHandler)tp.Handler); break;
                }
            }
            foreach (var child in node.GetVisualChildren())
                Walk(child);
        }
#endif
    }
}