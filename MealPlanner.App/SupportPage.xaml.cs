using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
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

        public SupportPage()
        {
            InitializeComponent();
            BuildDetails();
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
            text.Children.Add(new Label
            {
                Text = label,
                FontSize = 11,
                TextColor = ThemeHelper.TextMuted
            });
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

            var copyIcon = new Label
            {
                Text = "📋",
                FontSize = 18,
                VerticalOptions = LayoutOptions.Center
            };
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

                    // визуальный отклик
                    var original = row.BackgroundColor;
                    row.BackgroundColor = ThemeHelper.Primary;
                    await System.Threading.Tasks.Task.Delay(180);
                    row.BackgroundColor = original;
                }
                catch (Exception ex)
                {
                    StatusLabel.Text = AppTexts.HumanError(ex);
                }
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