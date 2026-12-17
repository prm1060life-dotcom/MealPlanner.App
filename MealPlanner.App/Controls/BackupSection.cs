using System;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App.Controls
{
    public static class BackupSection
    {
        public static View Build(Page page, ProfileStorage storage)
        {
            var v = new VerticalStackLayout { Spacing = 8 };
            v.Children.Add(new Label { Text = "🔐 Резервная копия", FontSize = 16, FontAttributes = FontAttributes.Bold, TextColor = ThemeHelper.Text });
            v.Children.Add(new Label { Text = "Профиль, семья, кладовка, недели и рецепты — в одном зашифрованном файле. Пароль знаешь только ты.", FontSize = 12, TextColor = ThemeHelper.TextMuted });

            var export = new Button { Text = "📤 Экспорт в файл", FontSize = 14, BackgroundColor = ThemeHelper.Primary, TextColor = Colors.White, CornerRadius = 12 };
            export.Clicked += async (s, e) =>
            {
                try
                {
                    string pass = await page.DisplayPromptAsync("Пароль для копии", "Придумай пароль (минимум 4 символа).", "Далее", "Отмена", maxLength: 64);
                    if (pass == null || pass.Length < 4) return;
                    var backup = new BackupService(storage);
                    string path = await backup.ExportAsync(pass);
                    await Share.Default.RequestAsync(new ShareFileRequest { Title = "Резервная копия MealPlanner", File = new ShareFile(path) });
                }
                catch (Exception ex) { await page.DisplayAlert("Ошибка", AppTexts.HumanError(ex), "Ок"); }
            };
            v.Children.Add(export);

            var import = new Button { Text = "📥 Импорт из файла", FontSize = 14, BackgroundColor = ThemeHelper.SurfaceAlt, TextColor = ThemeHelper.Text, CornerRadius = 12 };
            import.Clicked += async (s, e) =>
            {
                bool ok = await BackupFlow.ImportWithUiAsync(page, storage);
                if (ok) await page.DisplayAlert("Готово", "Профиль восстановлен. Открой «Меню».", "Отлично");
            };
            v.Children.Add(import);
            return v;
        }
    }
}