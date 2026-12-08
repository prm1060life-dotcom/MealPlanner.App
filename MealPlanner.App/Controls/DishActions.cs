using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;
using MealPlanner.Services;

namespace MealPlanner.App.Controls
{
    public static class DishActions
    {
        public static async Task ShowAsync(Page page, DayPlan day, int mealIndex, int dishIndex,
            UserProfile profile, MenuPlanner planner, ProfileStorage storage, Action refresh)
        {
            var dish = day.Meals[mealIndex].Dishes[dishIndex];
            var r = dish.Recipe;
            if (r == null) return;

            if (profile.Taste == null) profile.Taste = new TasteProfile();
            bool isDisliked = profile.Taste.IsDisliked(r.Id);
            var freq = profile.Taste.GetRecipeFrequency(r.Id);
            string note = profile.GetNote(r.Id);

            var options = new List<string>
            {
                "📋 Выбрать блюдо вручную",
                "✨ Похожие на любимые",
                "🔄 Заменить автоматически",
                "👨‍🍳 Режим готовки",
                "📖 Ингредиенты",
                "💰 Стоимость блюда",
                "📝 Заметка" + (string.IsNullOrEmpty(note) ? "" : " ✓"),
                isDisliked ? "😋 Убрать из нелюбимых" : "🚫 Не люблю это блюдо",
                "🔁 Хочу чаще" + (freq == FrequencyPreference.Often ? " ✓" : ""),
                "🐢 Хочу реже" + (freq == FrequencyPreference.Rarely ? " ✓" : ""),
                
            };

            string action = await page.DisplayActionSheet(r.Title, "Отмена", null, options.ToArray());
            if (action == null || action == "Отмена") return;

            try
            {
                if (action.StartsWith("📋"))
                {
                    await DishPicker.PickAsync(page, day, mealIndex, dishIndex,
                        profile, planner, storage, refresh);
                    return;
                }

                if (action.StartsWith("✨"))
                {
                    var allRecipes = RecipeRepository.GetAll();
                    var similar = RecipeSimilarity.FindSimilar(r, allRecipes, 12);
                    if (similar.Count == 0)
                    {
                        await page.DisplayAlert("Нет похожих",
                            "Не нашлось блюд с похожими продуктами.", "OK");
                        return;
                    }
                    var opts = new List<string>();
                    foreach (var s in similar)
                    {
                        string why = RecipeSimilarity.ExplainSimilarity(r, s);
                        opts.Add(s.Title + (why.Length > 0 ? "\n   " + why : ""));
                    }
                    string pick = await page.DisplayActionSheet(
                        "Похожие на «" + r.Title + "»", "Отмена", null, opts.ToArray());
                    if (pick == null || pick == "Отмена") return;

                    int idx = opts.IndexOf(pick);
                    if (idx < 0) return;
                    var chosen = similar[idx];

                    double need = day.Meals[mealIndex].TargetCalories;
                    for (int i = 0; i < day.Meals[mealIndex].Dishes.Count; i++)
                        if (i != dishIndex && day.Meals[mealIndex].Dishes[i].Recipe != null)
                            need -= day.Meals[mealIndex].Dishes[i].Calories;
                    if (need < 50) need = 50;

                    double portion = Math.Round(need / chosen.Calories * 4) / 4.0;
                    if (portion < 0.25) portion = 0.25;
                    if (portion > 10) portion = 10;

                    day.Meals[mealIndex].Dishes[dishIndex] =
                        new MealDish { Recipe = chosen, Portion = portion };
                    refresh();
                    return;
                }

                if (action.StartsWith("🔄"))
                {
                    var oldDish = new MealDish { Recipe = dish.Recipe, Portion = dish.Portion };
                    bool ok = planner.ReplaceDish(day, mealIndex, dishIndex, profile, RecipeRepository.GetAll());
                    if (!ok)
                    {
                        await page.DisplayAlert("Не получилось", AppTexts.ErrNoRecipes, "OK");
                        return;
                    }
                    refresh();

                    bool keep = await page.DisplayAlert("Блюдо заменено",
                        "Было: " + oldDish.Recipe.Title + "\nСтало: " +
                        day.Meals[mealIndex].Dishes[dishIndex].Recipe.Title,
                        "Оставить", "Вернуть прежнее");
                    if (!keep)
                    {
                        day.Meals[mealIndex].Dishes[dishIndex] = oldDish;
                        refresh();
                    }
                    return;
                }

                if (action.StartsWith("👨‍🍳"))
                {
                    var cookPage = new CookModePage(r, dish.Portion, profile);
                    cookPage.CookingCompleted += async (portions) =>
                    {
                        var record = CookingHelper.Cook(r, portions, profile.Pantry);
                        profile.CookedHistory.Add(record);
                        await storage.SaveProfileAsync(profile);
                        refresh();
                    };
                    await page.Navigation.PushModalAsync(cookPage);
                    return;
                }

                if (action.StartsWith("📖"))
                {
                    string ings = r.Ingredients != null
                        ? string.Join("\n", r.Ingredients.Select(x =>
                            "• " + IngredientNormalizer.DisplayName(x.ProductName) + " — " +
                            (x.AmountGrams * dish.Portion).ToString("F0") + " г"))
                        : "Ингредиенты не указаны";
                    string notePart = string.IsNullOrEmpty(note) ? "" : "\n\n📝 Заметка: " + note;
                    await page.DisplayAlert(r.Title, ings + notePart + "\n\n" + AppTexts.DataSourceShort, "Закрыть");
                    return;
                }

                if (action.StartsWith("💰"))
                {
                    var cache = new ProductCache(System.IO.Path.Combine(FileSystem.AppDataDirectory, "prices.db"));
                    var prices = new PriceService(cache);
                    var p = prices.DishPrice(dish);
                    var lines = new List<string>();
                    lines.Add("Стоимость: " + p.Text);
                    lines.Add("");
                    if (r.Ingredients != null)
                    {
                        foreach (var ing in r.Ingredients)
                        {
                            if (ing == null) continue;
                            lines.Add("• " + IngredientNormalizer.DisplayName(ing.ProductName) +
                                " " + (ing.AmountGrams * dish.Portion).ToString("F0") + " г");
                        }
                    }
                    lines.Add("");
                    lines.Add(AppTexts.PricesSource);
                    await page.DisplayAlert(r.Title, string.Join("\n", lines), "Закрыть");
                    return;
                }

                if (action.StartsWith("📝"))
                {
                    string newNote = await page.DisplayPromptAsync("Заметка к блюду",
                        r.Title + "\n\nНапример: меньше соли, сын не любит лук",
                        initialValue: note, accept: "Сохранить", cancel: "Отмена", maxLength: 200);
                    if (newNote == null) return;
                    profile.SetNote(r.Id, newNote);
                    await storage.SaveProfileAsync(profile);
                    refresh();
                    return;
                }

                if (action.StartsWith("🚫") || action.StartsWith("😋"))
                {
                    profile.Taste.ToggleDislike(r.Id);
                    await storage.SaveProfileAsync(profile);
                    refresh();
                    return;
                }

                if (action.StartsWith("🔁"))
                {
                    var newFreq = freq == FrequencyPreference.Often
                        ? FrequencyPreference.Normal : FrequencyPreference.Often;
                    profile.Taste.SetRecipeFrequency(r.Id, newFreq);
                    await storage.SaveProfileAsync(profile);
                    refresh();
                    return;
                }

                if (action.StartsWith("🐢"))
                {
                    var newFreq = freq == FrequencyPreference.Rarely
                        ? FrequencyPreference.Normal : FrequencyPreference.Rarely;
                    profile.Taste.SetRecipeFrequency(r.Id, newFreq);
                    await storage.SaveProfileAsync(profile);
                    refresh();
                    return;
                }

                if (action.StartsWith("🌐"))
                {
                    if (r.Instructions != null && r.Instructions.StartsWith("http"))
                        await Launcher.Default.OpenAsync(r.Instructions);
                    return;
                }
            }
            catch (Exception ex)
            {
                await page.DisplayAlert("Ошибка", AppTexts.HumanError(ex), "OK");
            }
        }
    }
}