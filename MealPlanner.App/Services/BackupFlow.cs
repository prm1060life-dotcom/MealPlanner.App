using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using MealPlanner.Core;

namespace MealPlanner.App.Services
{
    public static class BackupFlow
    {
        // Общий поток импорта: выбор файла -> пароль -> восстановление.
        // Используется и в SupportPage (рядом с экспортом), и при первом запуске.
        public static async Task<bool> ImportWithUiAsync(Page page, ProfileStorage storage)
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Выбери файл .mpbackup",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.Android, new[] { "application/octet-stream", "*/*" } }
                })
            });
            if (result == null) return false;

            string pass = await page.DisplayPromptAsync("Пароль копии",
                "Введи пароль, который задавал при экспорте.", "Восстановить", "Отмена", maxLength: 64);
            if (pass == null) return false;

            try
            {
                var backup = new BackupService(storage);
                var profile = await backup.ImportAsync(result.FullPath, pass);
                profile.EnsureFamily();
                await storage.SaveProfileAsync(profile);
                await page.DisplayAlert("Готово", "Данные восстановлены.", "Отлично");
                return true;
            }
            catch (CryptographicException)
            {
                await page.DisplayAlert("Ошибка", "Неверный пароль или файл повреждён.", "Ок");
                return false;
            }
            catch (Exception ex)
            {
                await page.DisplayAlert("Ошибка", ex.Message, "Ок");
                return false;
            }
        }
    }
}