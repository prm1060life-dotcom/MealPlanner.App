using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Data;
using MealPlanner.Services;

namespace MealPlanner.App
{
    public partial class TemplatesPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;

        public TemplatesPage(ProfileStorage storage)
        {
            InitializeComponent();
            _storage = storage;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            LoadAsync();
        }

        private async void LoadAsync()
        {
            try
            {
                _profile = await _storage.LoadProfileAsync() ?? new UserProfile();
                if (_profile.WeekTemplates == null) _profile.WeekTemplates = new List<WeekTemplate>();
                Render();
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void Render()
        {
            TemplatesPanel.Children.Clear();

            if (_profile.WeekTemplates.Count == 0)
            {
                TemplatesPanel.Children.Add(new Label
                {
                    Text = "Пока нет сохранённых недель.\n\nСобери удачное меню в разделе «Всё меню», затем вернись сюда и сохрани его как шаблон.",
                    Style = (Style)Application.Current.Resources["CaptionLabel"],
                    Margin = new Thickness(0, 10)
                });
                return;
            }

            foreach (var t in _profile.WeekTemplates.ToList())
            {
                var captured = t;
                var card = new Border
                {
                    Style = (Style)Application.Current.Resources["Card"],
                    Padding = new Thickness(14)
                };
                var layout = new VerticalStackLayout { Spacing = 8 };

                layout.Children.Add(new Label
                {
                    Text = captured.Name,
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold
                });
                layout.Children.Add(new Label
                {
                    Text = captured.DaysCount + " дней · создано " + captured.CreatedAt.ToString("dd.MM.yyyy"),
                    Style = (Style)Application.Current.Resources["CaptionLabel"]
                });

                var buttons = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    },
                    ColumnSpacing = 8
                };

                var applyBtn = new Button
                {
                    Text = "Применить",
                    Style = (Style)Application.Current.Resources["PrimaryButton"],
                    HeightRequest = 40,
                    FontSize = 13
                };
                applyBtn.Clicked += async (s, e) => await ApplyTemplate(captured);
                buttons.Children.Add(applyBtn);

                var delBtn = new Button
                {
                    Text = "🗑",
                    WidthRequest = 44,
                    HeightRequest = 40,
                    Padding = new Thickness(0),
                    FontSize = 15,
                    CornerRadius = 10,
                    BackgroundColor = ThemeHelper.SurfaceAlt,
                    TextColor = ThemeHelper.Danger
                };
                delBtn.Clicked += async (s, e) =>
                {
                    bool ok = await DisplayAlert("Удалить шаблон?",
                        captured.Name + " будет удалён.", "Удалить", "Отмена");
                    if (!ok) return;
                    _profile.WeekTemplates.Remove(captured);
                    await _storage.SaveProfileAsync(_profile);
                    Render();
                    StatusLabel.Text = "Шаблон удалён";
                };
                Grid.SetColumn(delBtn, 1);
                buttons.Children.Add(delBtn);

                layout.Children.Add(buttons);
                card.Content = layout;
                TemplatesPanel.Children.Add(card);
            }
        }

        private async Task ApplyTemplate(WeekTemplate template)
        {
            try
            {
                string period = await DisplayActionSheet(
                    "Куда применить «" + template.Name + "»?",
                    "Отмена", null,
                    "На ближайшую неделю",
                    "На ближайший месяц (повторять)",
                    "Только на сегодня");

                if (period == null || period == "Отмена") return;

                StatusLabel.Text = "Применяю шаблон...";

               
                var recipes = RecipeRepository.GetAll();
                var planner = new MenuPlanner();

                int days = period.Contains("месяц") ? 30 : (period.Contains("сегодня") ? 1 : 7);
                var budget = new BudgetSettings
                {
                    Amount = _profile.Budget != null ? _profile.Budget.Amount : 0,
                    Period = days == 1 ? PlanPeriod.Day : (days == 7 ? PlanPeriod.Week : PlanPeriod.Month)
                };

                var plan = await Task.Run(() => planner.BuildPlan(_profile, budget, recipes));

                // Применяем шаблон циклически если дней больше чем в шаблоне
                int templateDays = template.DaysCount;
                if (templateDays > 0)
                {
                    for (int offset = 0; offset < plan.Count; offset += templateDays)
                    {
                        var chunk = plan.Skip(offset).Take(templateDays).ToList();
                        WeekTemplateHelper.ApplyTo(template, chunk, recipes);
                    }
                }

                // Сохраняем применённый план во временное хранилище
                PendingPlan.Set(plan);

                StatusLabel.Text = "✅ Шаблон применён к " + days + " дням";
                await DisplayAlert("Готово",
                    "Меню обновлено по шаблону «" + template.Name + "».\n\nОткрой «Всё меню», чтобы увидеть результат.",
                    "Открыть меню");

                RootPage.Go("menu");
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private async void OnSaveCurrentClicked(object sender, EventArgs e)
        {
            try
            {
                string name = await DisplayPromptAsync("Название шаблона",
                    "Как назвать эту неделю?",
                    initialValue: "Моя неделя " + DateTime.Today.ToString("dd.MM"),
                    accept: "Сохранить", cancel: "Отмена", maxLength: 40);
                if (name == null) return;

                StatusLabel.Text = "Сохраняю...";

                
                var recipes = RecipeRepository.GetAll();
                var planner = new MenuPlanner();

                var budget = new BudgetSettings
                {
                    Amount = _profile.Budget != null ? _profile.Budget.Amount : 0,
                    Period = PlanPeriod.Week
                };
                var plan = await Task.Run(() => planner.BuildPlan(_profile, budget, recipes));

                var template = WeekTemplateHelper.FromPlan(plan, name.Trim(), 7);
                _profile.WeekTemplates.Add(template);
                await _storage.SaveProfileAsync(_profile);

                Render();
                StatusLabel.Text = "✅ Шаблон «" + name + "» сохранён";
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }
    }

    // Временное хранилище применённого плана
    public static class PendingPlan
    {
        private static List<DayPlan> _plan;
        private static DateTime _setAt;

        public static void Set(List<DayPlan> plan)
        {
            _plan = plan;
            _setAt = DateTime.Now;
        }

        public static List<DayPlan> Take()
        {
            // действует 5 минут
            if (_plan == null || (DateTime.Now - _setAt).TotalMinutes > 5) return null;
            var p = _plan;
            _plan = null;
            return p;
        }
    }
}