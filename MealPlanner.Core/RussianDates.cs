using System;

namespace MealPlanner.Core
{
    public static class RussianDates
    {
        private static readonly string[] MonthsGen =
        {
            "января","февраля","марта","апреля","мая","июня",
            "июля","августа","сентября","октября","ноября","декабря"
        };

        private static readonly string[] WeekFull =
        {
            "понедельник","вторник","среда","четверг","пятница","суббота","воскресенье"
        };

        private static readonly string[] WeekShort =
        {
            "пн","вт","ср","чт","пт","сб","вс"
        };

        // "3 декабря"
        public static string DayMonth(DateTime d)
        {
            return d.Day + " " + MonthsGen[d.Month - 1];
        }

        // "четверг"
        public static string WeekDay(DateTime d)
        {
            int idx = ((int)d.DayOfWeek + 6) % 7;   // Monday=0
            return WeekFull[idx];
        }

        // "чт"
        public static string WeekDayShort(DateTime d)
        {
            int idx = ((int)d.DayOfWeek + 6) % 7;
            return WeekShort[idx];
        }

        // "Сегодня, 3 декабря" / "чт, 4 декабря"
        public static string DayLabel(DateTime d)
        {
            if (d.Date == DateTime.Today) return "Сегодня, " + DayMonth(d);
            if (d.Date == DateTime.Today.AddDays(1)) return "Завтра, " + DayMonth(d);
            return WeekDayShort(d) + ", " + DayMonth(d);
        }

        // Для пилюли календаря: "Сегодня" / "Пт 4"
        public static string PillLabel(DateTime d)
        {
            if (d.Date == DateTime.Today) return "Сегодня";
            if (d.Date == DateTime.Today.AddDays(1)) return "Завтра";
            string s = WeekDayShort(d);
            return char.ToUpper(s[0]) + s.Substring(1) + " " + d.Day;
        }

        // "3 дек" — короткая дата
        public static string Short(DateTime d)
        {
            string[] m = { "янв", "фев", "мар", "апр", "мая", "июн", "июл", "авг", "сен", "окт", "ноя", "дек" };
            return d.Day + " " + m[d.Month - 1];
        }

        public static string TimeAgo(DateTime t)
        {
            var span = DateTime.Now - t;
            if (span.TotalMinutes < 1) return "только что";
            if (span.TotalMinutes < 60) return ((int)span.TotalMinutes) + " мин назад";
            if (span.TotalHours < 24) return ((int)span.TotalHours) + " ч назад";
            return ((int)span.TotalDays) + " дн назад";
        }
    }
}