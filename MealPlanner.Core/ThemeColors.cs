namespace MealPlanner.Core
{
    public static class ThemeColors
    {
        // Светлая тема
        public const string BgLight = "#F6F8F4";
        public const string SurfaceLight = "#FFFFFF";
        public const string SurfaceAltLight = "#EEF2E9";
        public const string FieldBgLight = "#F2F5F0";
        public const string BorderLight = "#DDE5DA";
        public const string PrimaryLight = "#2E7D4F";
        public const string TextLight = "#12211A";
        public const string TextMutedLight = "#4F6157";
        public const string DangerLight = "#C62828";
        public const string WarningLight = "#A66200";
        public const string HeartEmptyLight = "#4F6157";
        public const string HeartFilledLight = "#D32F2F";

        public const string KcalTextLight = "#A85400";
        public const string KcalBgLight = "#FFF3E5";
        public const string ProteinTextLight = "#1F6B42";
        public const string ProteinBgLight = "#E8F7EE";
        public const string FatTextLight = "#8A6100";
        public const string FatBgLight = "#FFF7DC";
        public const string CarbTextLight = "#1D4ED8";
        public const string CarbBgLight = "#E8F1FF";

        // Тёмная тема
        public const string BgDark = "#121714";
        public const string SurfaceDark = "#1B231E";
        public const string SurfaceAltDark = "#243029";
        public const string FieldBgDark = "#2A3630";
        public const string BorderDark = "#2E3A33";
        public const string PrimaryDark = "#5FD08A";
        public const string TextDark = "#EAF5EE";
        public const string TextMutedDark = "#A8BCAF";
        public const string DangerDark = "#FF8A80";
        public const string WarningDark = "#FFC46B";
        public const string HeartEmptyDark = "#A8BCAF";
        public const string HeartFilledDark = "#FF6B6B";

        public const string KcalTextDark = "#FFB86B";
        public const string KcalBgDark = "#3A2A15";
        public const string ProteinTextDark = "#6BE3A2";
        public const string ProteinBgDark = "#14301F";
        public const string FatTextDark = "#FFD66B";
        public const string FatBgDark = "#332A10";
        public const string CarbTextDark = "#8FC5FF";
        public const string CarbBgDark = "#152438";

        public static string Surface(bool d) { return d ? SurfaceDark : SurfaceLight; }
        public static string SurfaceAlt(bool d) { return d ? SurfaceAltDark : SurfaceAltLight; }
        public static string FieldBg(bool d) { return d ? FieldBgDark : FieldBgLight; }
        public static string Primary(bool d) { return d ? PrimaryDark : PrimaryLight; }
        public static string Text(bool d) { return d ? TextDark : TextLight; }
        public static string TextMuted(bool d) { return d ? TextMutedDark : TextMutedLight; }
        public static string Danger(bool d) { return d ? DangerDark : DangerLight; }
        public static string Warning(bool d) { return d ? WarningDark : WarningLight; }
        public static string Border(bool d) { return d ? BorderDark : BorderLight; }
        public static string HeartEmpty(bool d) { return d ? HeartEmptyDark : HeartEmptyLight; }
        public static string HeartFilled(bool d) { return d ? HeartFilledDark : HeartFilledLight; }
    }
}