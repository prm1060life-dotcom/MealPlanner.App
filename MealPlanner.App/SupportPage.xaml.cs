using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Storage;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public partial class SupportPage : ContentPage
    {
        private const string BankName = "Приорбанк";
        private const string EripNumber = "7000095056522";
        private const string Iban = "BY44PJCB30147000095056522933";
        private const string Bic = "PJCBBY2X";
        private const string CardNumber = "4916 9896 3244 4625";
        private const string CardExpiry = "12/29";

        private readonly ProfileStorage _storage;

        public SupportPage(ProfileStorage storage)
        {
            InitializeComponent();
            _storage = storage;
            BuildDetails();
            BuildBackupSection();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            AndroidThemeFix.ApplyToAll(this);
        }

        private void BuildDetails()
        {
            DetailsPanel.Children.Clear();

            AddRow("Банк", BankName, BankName, false);
            AddRow("Номер для ЕРИП", EripNumber, EripNumber, true);
            AddRow("IBAN", Iban, Iban, true);
            AddRow("БИК банка", Bic, Bic, true);
            AddRow("Номер карты", CardNumber, CardNumber.Replace(" ", ""), true);
            AddRow("Срок действия", CardExpiry, CardExpiry, false);
        }

        private void BuildBackupSection()
        {
            DetailsPanel.Children.Add(new Label
            {
                Text = "🔐 Резервная копия",
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                TextColor = ThemeHelper.Text,
                Margin = new Thickness(0, 16, 0, 0)
            });
            DetailsPanel.Children.Add(new Label
            {
                Text = "Профиль, семья, кладовка, недели и заметки — в одном зашифрованном файле. " +
                       "Пароль знаешь только ты: без него копию не открыть.",
                FontSize = 12,
                TextColor = ThemeHelper.TextMuted
            });

            var export = new Button
            {
                Text = "📤 Экспорт в файл",
                FontSize = 14,
                BackgroundColor = ThemeHelper.Primary,
                TextColor = Colors.White,
                CornerRadius = 12
            };
            export.Clicked += OnExportClicked;
            DetailsPanel.Children.Add(export);

            var import = new Button
            {
                Text = "📥 Импорт из файла",
                FontSize = 14,
                BackgroundColor = ThemeHelper.SurfaceAlt,
                TextColor = ThemeHelper.Text,
                CornerRadius = 12
            };
            import.Clicked += OnImportClicked;
            DetailsPanel.Children.Add(import);
        }

        private async void OnExportClicked(object sender, EventArgs e)
        {
            try
            {
                string pass = await DisplayPromptAsync("Пароль для копии",
                    "Придумай пароль (минимум 4 символа). Запомни его — без него копию не восстановить.",
                    "Далее", "Отмена", maxLength: 64);
                if (pass == null) return;
                if (pass.Length < 4) { StatusLabel.Text = "Пароль слишком короткий"; return; }

                var backup = new BackupService(_storage);
                string path = await backup.ExportAsync(pass);

                await Share.Default.RequestAsync(new ShareFileRequest
                {
                    Title = "Резервная копия MealPlanner",
                    File = new ShareFile(path)
                });
                StatusLabel.Text = "✅ Копия создана. Сохрани файл в надёжное место.";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async void OnImportClicked(object sender, EventArgs e)
        {
            try
            {
                bool ok = await DisplayAlert("Восстановить копию?",
                    "Текущий профиль, кладовка и планы будут ЗАМЕНЕНЫ данными из файла.",
                    "Продолжить", "Отмена");
                if (!ok) return;

                var result = await FilePicker.Default.PickAsync(new PickOptions
                {
                    PickerTitle = "Выбери файл .mpbackup",
                    FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                    {
                        { DevicePlatform.Android, new[] { "application/octet-stream", "*/*" } }
                    })
                });
                if (result == null) return;

                string pass = await DisplayPromptAsync("Пароль копии",
                    "Введи пароль, который задавал при экспорте.", "Восстановить", "Отмена", maxLength: 64);
                if (pass == null) return;

                var backup = new BackupService(_storage);
                var profile = await backup.ImportAsync(result.FullPath, pass);
                profile.EnsureFamily();
                await _storage.SaveProfileAsync(profile);

                StatusLabel.Text = "✅ Профиль восстановлен";
                await DisplayAlert("Готово",
                    "Данные восстановлены. Открой «Меню» — оно пересоберётся по твоим данным.", "Отлично");
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                StatusLabel.Text = "❌ Неверный пароль или файл повреждён";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void AddRow(string label, string display, string copyValue, bool monospace)
        {
            var row = new Border
            {
                BackgroundColor = ThemeHelper.SurfaceAlt,
                StrokeThickness = 0,
                Padding = new Thickness(12, 10),
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                HorizontalOptions = LayoutOptions.Fill
            };

            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 8
            };

            var text = new VerticalStackLayout { Spacing = 2 };
            text.Children.Add(new Label { Text = label, FontSize = 11, TextColor = ThemeHelper.TextMuted });
            text.Children.Add(new Label
            {
                Text = display,
                FontSize = monospace ? 15 : 14,
                FontAttributes = FontAttributes.Bold,
                FontFamily = monospace ? "Courier New" : null,
                TextColor = ThemeHelper.Text,
                LineBreakMode = LineBreakMode.CharacterWrap
            });
            grid.Children.Add(text);

            var copyIcon = new Label { Text = "📋", FontSize = 18, VerticalOptions = LayoutOptions.Center };
            Grid.SetColumn(copyIcon, 1);
            grid.Children.Add(copyIcon);

            row.Content = grid;

            var tap = new TapGestureRecognizer();
            tap.Tapped += async (s, e) =>
            {
                try
                {
                    await Clipboard.Default.SetTextAsync(copyValue);
                    StatusLabel.Text = "✅ Скопировано: " + label;
                    var original = row.BackgroundColor;
                    row.BackgroundColor = ThemeHelper.Primary;
                    await Task.Delay(180);
                    row.BackgroundColor = original;
                }
                catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
            };
            row.GestureRecognizers.Add(tap);

            DetailsPanel.Children.Add(row);
        }

        private async void OnCopyEripClicked(object sender, EventArgs e)
        {
            try
            {
                await Clipboard.Default.SetTextAsync(EripNumber);
                StatusLabel.Text = "✅ Номер ЕРИП скопирован";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async void OnCopyAllClicked(object sender, EventArgs e)
        {
            try
            {
                var sb = new StringBuilder();
                sb.AppendLine("Поддержка разработки MealPlanner");
                sb.AppendLine();
                sb.AppendLine("Банк: " + BankName);
                sb.AppendLine("Номер для ЕРИП: " + EripNumber);
                sb.AppendLine("IBAN: " + Iban);
                sb.AppendLine("БИК: " + Bic);
                sb.AppendLine("Номер карты: " + CardNumber);
                sb.AppendLine("Срок действия: " + CardExpiry);

                await Clipboard.Default.SetTextAsync(sb.ToString());
                StatusLabel.Text = "✅ Все реквизиты скопированы";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }
    }
}