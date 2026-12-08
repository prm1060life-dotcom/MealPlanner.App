using System;

namespace MealPlanner.Core
{
    public static class AppTexts
    {
        public const string DataSource = "Взято из открытых источников сети интернет";
        public const string DataSourceShort = "Из открытых источников";
        public const string RecipesSource = "Рецепты взяты из открытых источников сети интернет";
        public const string PricesSource = "Цены взяты из открытых источников сети интернет";
        public const string OpenRecipe = "📖 Открыть источник";
        public const string RecipeDetails = "📖 Ингредиенты";

        public const string Disclaimer =
            "Расчёты справочные и не являются медицинской рекомендацией. " +
            "Рецепты и цены взяты из открытых источников сети интернет.";

        public const string ErrNetwork = "Нет связи с интернетом. Данные обновятся позже";
        public const string ErrSave = "Не удалось сохранить. Попробуй ещё раз";
        public const string ErrLoad = "Не удалось загрузить данные. Проверь интернет";
        public const string ErrPrices = "Цены временно недоступны. Показываем сохранённые";
        public const string ErrNoRecipes = "Нет подходящих рецептов. Попробуй смягчить ограничения";
        public const string ErrProfile = "Заполни возраст, вес и рост в профиле";

        public static string HumanError(Exception ex)
        {
            if (ex == null) return "Что-то пошло не так. Попробуй ещё раз";

            string t = ex.GetType().Name;
            string m = ex.Message != null ? ex.Message.ToLower() : "";

            if (t.Contains("HttpRequest") || t.Contains("Socket") || t.Contains("WebException") ||
                m.Contains("network") || m.Contains("connection") || m.Contains("timeout") ||
                m.Contains("nodename") || m.Contains("no such host"))
                return ErrNetwork;

            if (t.Contains("SQLite") || m.Contains("database") || m.Contains("disk"))
                return ErrSave;

            if (t.Contains("TaskCanceled") || t.Contains("Timeout"))
                return "Превышено время ожидания. Проверь интернет";

            if (t.Contains("Json") || t.Contains("Serialization"))
                return "Данные пришли в неверном формате. Попробуй обновить позже";

            if (t.Contains("UnauthorizedAccess") || t.Contains("Security"))
                return "Нет доступа к хранилищу. Проверь разрешения приложения";

            if (t.Contains("OutOfMemory"))
                return "Недостаточно памяти. Закрой другие приложения";

            return "Не получилось выполнить действие. Попробуй ещё раз";
        }
    }
}