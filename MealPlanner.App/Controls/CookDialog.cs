using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using MealPlanner.Core;

namespace MealPlanner.App.Controls
{
    // Результат диалога готовки
    public class CookResult
    {
        public double TotalPortions { get; set; }      // сколько приготовили всего
        public double EatenNow { get; set; }           // сколько съели сразу
        public double StoredPortions { get; set; }     // сколько отложили
        public StoragePlace StorePlace { get; set; }   // куда отложили
        public bool Cancelled { get; set; }
    }

    public static class CookDialog
    {
        // Старый метод для совместимости — возвращает просто порции
        public static async Task<double> AskPortionsAsync(Page page, Recipe recipe,
            List<PantryItem> pantry, double defaultPortions)
        {
            var r = await AskFullAsync(page, recipe, pantry, defaultPortions);
            return r.Cancelled ? 0 : r.TotalPortions;
        }

        // Новый полный диалог: порции + остатки
        public static async Task<CookResult> AskFullAsync(Page page, Recipe recipe,
            List<PantryItem> pantry, double defaultPortions)
        {
            var result = new CookResult();
            double def = defaultPortions > 0 ? defaultPortions : 1.0;

            // ШАГ 1: сколько порций готовим
            string preview = BuildPreview(recipe, def, pantry);
            string action = await page.DisplayActionSheet(
                recipe.Title + "\nПорций: " + def.ToString("0.##") + "\n\n" + preview,
                "Отмена", null,
                "✓ Готовлю " + def.ToString("0.##") + " пор.",
                "0.5 порции", "1 порция", "1.5 порции", "2 порции",
                "3 порции", "4 порции", "Своё количество...");

            if (action == null || action == "Отмена")
            {
                result.Cancelled = true;
                return result;
            }

            double chosen;
            if (action.StartsWith("✓")) chosen = def;
            else if (action == "0.5 порции") chosen = 0.5;
            else if (action == "1 порция") chosen = 1.0;
            else if (action == "1.5 порции") chosen = 1.5;
            else if (action == "2 порции") chosen = 2.0;
            else if (action == "3 порции") chosen = 3.0;
            else if (action == "4 порции") chosen = 4.0;
            else
            {
                string r = await page.DisplayPromptAsync("Сколько порций?",
                    recipe.Title + "\nВведите количество, например 2.5",
                    initialValue: def.ToString("0.##"),
                    keyboard: Keyboard.Numeric, accept: "Далее", cancel: "Отмена");
                if (r == null) { result.Cancelled = true; return result; }
                if (!double.TryParse(r.Replace(',', '.'), NumberStyles.Any,
                    CultureInfo.InvariantCulture, out chosen) || chosen <= 0 || chosen > 30)
                {
                    await page.DisplayAlert("Некорректно", "Введите число от 0.1 до 30", "OK");
                    result.Cancelled = true;
                    return result;
                }
            }

            // Подтверждение списания
            string preview2 = BuildPreview(recipe, chosen, pantry);
            string confirm = await page.DisplayActionSheet(
                recipe.Title + "\nГотовим: " + chosen.ToString("0.##") + " пор.\n\n" + preview2,
                "Отмена", null, "✓ Подтвердить");

            if (confirm == null || confirm == "Отмена")
            {
                result.Cancelled = true;
                return result;
            }

            result.TotalPortions = chosen;

            // ШАГ 2: съедаем всё сразу или откладываем?
            if (chosen >= 1.0)
            {
                string leftoverChoice = await page.DisplayActionSheet(
                    "Съедаешь всё сразу?\n\nПриготовлено " + chosen.ToString("0.##") + " пор.",
                    "Съем всё сразу", null,
                    "🍽 Съем всё сейчас",
                    "❄️ Отложу часть в холодильник",
                    "🧊 Отложу часть в морозилку");

                if (leftoverChoice == null || leftoverChoice.StartsWith("🍽"))
                {
                    result.EatenNow = chosen;
                    result.StoredPortions = 0;
                    return result;
                }

                // Сколько отложить
                var options = new List<string>();
                for (double p = 0.5; p < chosen; p += 0.5)
                    options.Add(p.ToString("0.#") + " порции отложить");
                options.Add("Своё количество...");

                string storePick = await page.DisplayActionSheet(
                    "Сколько отложить?\nОстальное (" + chosen.ToString("0.##") + " пор.) съешь сейчас",
                    "Отмена", null, options.ToArray());

                if (storePick == null || storePick == "Отмена")
                {
                    result.EatenNow = chosen;
                    return result;
                }

                double toStore;
                if (storePick.StartsWith("Своё"))
                {
                    string r = await page.DisplayPromptAsync("Сколько отложить?",
                        "Из " + chosen.ToString("0.##") + " приготовленных порций",
                        initialValue: (chosen / 2).ToString("0.##"),
                        keyboard: Keyboard.Numeric, accept: "OK", cancel: "Отмена");
                    if (r == null || !double.TryParse(r.Replace(',', '.'), NumberStyles.Any,
                        CultureInfo.InvariantCulture, out toStore) || toStore <= 0 || toStore >= chosen)
                    {
                        result.EatenNow = chosen;
                        return result;
                    }
                }
                else
                {
                    int spaceIdx = storePick.IndexOf(' ');
                    if (spaceIdx <= 0 || !double.TryParse(storePick.Substring(0, spaceIdx).Replace('.', ','),
                        NumberStyles.Any, CultureInfo.InvariantCulture, out toStore))
                    {
                        result.EatenNow = chosen;
                        return result;
                    }
                }

                result.StoredPortions = toStore;
                result.EatenNow = chosen - toStore;
                result.StorePlace = leftoverChoice.StartsWith("🧊")
                    ? StoragePlace.Freezer : StoragePlace.Fridge;
            }
            else
            {
                result.EatenNow = chosen;
            }

            return result;
        }

        private static string BuildPreview(Recipe recipe, double portions, List<PantryItem> pantry)
        {
            if (recipe.Ingredients == null || recipe.Ingredients.Count == 0)
                return "Ингредиенты не указаны";

            var lines = new List<string>();
            lines.Add("Спишется из кладовки:");
            foreach (var ing in recipe.Ingredients)
            {
                if (ing == null || string.IsNullOrWhiteSpace(ing.ProductName)) continue;
                string canon = IngredientNormalizer.Normalize(ing.ProductName);
                double need = ing.AmountGrams * portions;
                double have = PantryHelper.AmountOf(pantry, canon);
                double take = Math.Min(have, need);
                string name = IngredientNormalizer.DisplayName(ing.ProductName);

                if (have <= 0)
                    lines.Add("• " + name + " " + Fmt(need) + " — нет дома");
                else if (take >= need - 0.5)
                    lines.Add("• " + name + " −" + Fmt(need) + " (останется " + Fmt(have - need) + ")");
                else
                    lines.Add("• " + name + " −" + Fmt(take) + " из " + Fmt(need) + " ⚠");
            }
            return string.Join("\n", lines);
        }

        private static string Fmt(double g)
        {
            if (g < 0) g = 0;
            return g >= 1000 ? (g / 1000.0).ToString("0.##") + " кг" : g.ToString("F0") + " г";
        }
    }
}