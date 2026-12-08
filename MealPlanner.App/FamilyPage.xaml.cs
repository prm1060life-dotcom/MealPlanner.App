using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public partial class FamilyPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;

        // Ссылки на элементы карточек для точечного обновления
        private class MemberCardRef
        {
            public string MemberId;
            public Label SummaryLabel;
            public Label MacrosLabel;
            public Label LikedLabel;
            public Label DislikedLabel;
        }

        private readonly List<MemberCardRef> _cardRefs = new List<MemberCardRef>();

        public FamilyPage(ProfileStorage storage)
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
                _profile.EnsureFamily();
                Render();
            }
            catch (Exception ex) { StatusLabel.Text = AppTexts.HumanError(ex); }
        }

        private void Render()
        {
            _cardRefs.Clear();

            var macros = MacroCalculator.CalculateDaily(_profile);
            int children = FamilyHelper.ChildCount(_profile.Family);
            SummaryLabel.Text = $"{_profile.PeopleCount} чел." +
                (children > 0 ? $" (детей: {children})" : "") +
                $" · {macros.Calories:F0} ккал/день на всех";

            MembersPanel.Children.Clear();

            foreach (var member in _profile.Family.ToList())
            {
                var captured = member;
                var card = new Border
                {
                    Style = (Style)Application.Current.Resources["Card"],
                    Padding = new Thickness(14)
                };
                var layout = new VerticalStackLayout { Spacing = 8 };

                var head = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Auto)
                    },
                    ColumnSpacing = 6
                };

                var info = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
                info.Children.Add(new Label
                {
                    Text = captured.DisplayName + (captured.IsPrimary ? " (основной)" : ""),
                    FontSize = 16,
                    FontAttributes = FontAttributes.Bold
                });

                var summaryLbl = new Label
                {
                    Text = captured.Summary,
                    Style = (Style)Application.Current.Resources["CaptionLabel"]
                };
                info.Children.Add(summaryLbl);

                var macrosLbl = new Label { FontSize = 11, TextColor = ThemeHelper.Primary };
                if (captured.IsValid)
                {
                    var one = MacroCalculator.CalculateForOne(captured.Age, captured.WeightKg,
                        captured.HeightCm, captured.Gender, captured.Activity, captured.Goal,
                        captured.IsChild, captured.Diet);
                    macrosLbl.Text = $"{one.Calories:F0} ккал · Б {one.Proteins:F0} · Ж {one.Fats:F0} · У {one.Carbs:F0}";
                }
                info.Children.Add(macrosLbl);

                var likedLbl = new Label
                {
                    FontSize = 11,
                    TextColor = ThemeHelper.TextMuted,
                    IsVisible = false
                };
                info.Children.Add(likedLbl);

                var dislikedLbl = new Label
                {
                    FontSize = 11,
                    TextColor = ThemeHelper.Danger,
                    IsVisible = false
                };
                info.Children.Add(dislikedLbl);

                // запоминаем ссылки
                var refs = new MemberCardRef
                {
                    MemberId = captured.Id,
                    SummaryLabel = summaryLbl,
                    MacrosLabel = macrosLbl,
                    LikedLabel = likedLbl,
                    DislikedLabel = dislikedLbl
                };
                _cardRefs.Add(refs);
                UpdateCardLabels(captured, refs);

                head.Children.Add(info);

                if (!captured.IsPrimary)
                {
                    var delBtn = new Button
                    {
                        Text = "🗑",
                        WidthRequest = 40,
                        HeightRequest = 40,
                        Padding = new Thickness(0),
                        FontSize = 15,
                        CornerRadius = 10,
                        BackgroundColor = ThemeHelper.SurfaceAlt,
                        TextColor = ThemeHelper.Danger
                    };
                    delBtn.Clicked += async (s, e) =>
                    {
                        bool ok = await DisplayAlert("Удалить?",
                            captured.DisplayName + " будет удалён из семьи.", "Удалить", "Отмена");
                        if (!ok) return;
                        _profile.Family.Remove(captured);
                        await SaveAsync();
                        Render();
                    };
                    Grid.SetColumn(delBtn, 1);
                    head.Children.Add(delBtn);
                }

                layout.Children.Add(head);

                var btnRow = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Star)
                    },
                    ColumnSpacing = 6
                };

                var dataBtn = new Button
                {
                    Text = "📋 Данные",
                    FontSize = 12,
                    HeightRequest = 38,
                    CornerRadius = 10,
                    BackgroundColor = ThemeHelper.SurfaceAlt,
                    TextColor = ThemeHelper.Text
                };
                dataBtn.Clicked += async (s, e) => await EditData(captured);
                btnRow.Children.Add(dataBtn);

                var allergyBtn = new Button
                {
                    Text = "⚠️ Аллергии",
                    FontSize = 12,
                    HeightRequest = 38,
                    CornerRadius = 10,
                    BackgroundColor = ThemeHelper.SurfaceAlt,
                    TextColor = ThemeHelper.Text
                };
                allergyBtn.Clicked += async (s, e) => await EditAllergies(captured);
                Grid.SetColumn(allergyBtn, 1);
                btnRow.Children.Add(allergyBtn);

                var tasteBtn = new Button
                {
                    Text = "😋 Вкусы",
                    FontSize = 12,
                    HeightRequest = 38,
                    CornerRadius = 10,
                    BackgroundColor = ThemeHelper.SurfaceAlt,
                    TextColor = ThemeHelper.Text
                };
                tasteBtn.Clicked += async (s, e) => await EditTaste(captured);
                Grid.SetColumn(tasteBtn, 2);
                btnRow.Children.Add(tasteBtn);

                layout.Children.Add(btnRow);
                card.Content = layout;
                MembersPanel.Children.Add(card);
            }
        }

        // Точечное обновление текстов карточки без пересоздания
        private void UpdateCardLabels(FamilyMember m, MemberCardRef refs)
        {
            refs.SummaryLabel.Text = m.Summary;

            if (m.IsValid)
            {
                var one = MacroCalculator.CalculateForOne(m.Age, m.WeightKg, m.HeightCm,
                    m.Gender, m.Activity, m.Goal, m.IsChild, m.Diet);
                refs.MacrosLabel.Text = $"{one.Calories:F0} ккал · Б {one.Proteins:F0} · Ж {one.Fats:F0} · У {one.Carbs:F0}";
            }
            else refs.MacrosLabel.Text = "";

            if (m.Taste != null && m.Taste.LikedCategories != null && m.Taste.LikedCategories.Count > 0)
            {
                refs.LikedLabel.Text = "😋 Любит: " + string.Join(", ",
                    m.Taste.LikedCategories.Select(c => DishCategories.Title(c)));
                refs.LikedLabel.IsVisible = true;
            }
            else refs.LikedLabel.IsVisible = false;

            if (m.Taste != null && m.Taste.DislikedCategories != null && m.Taste.DislikedCategories.Count > 0)
            {
                refs.DislikedLabel.Text = "🚫 Не ест: " + string.Join(", ",
                    m.Taste.DislikedCategories.Select(c => DishCategories.Title(c)));
                refs.DislikedLabel.IsVisible = true;
            }
            else refs.DislikedLabel.IsVisible = false;
        }

        private void RefreshCard(string memberId)
        {
            var m = _profile.Family.Find(x => x.Id == memberId);
            if (m == null) return;
            var refs = _cardRefs.Find(r => r.MemberId == memberId);
            if (refs == null) return;
            UpdateCardLabels(m, refs);

            // обновляем общую сводку
            var macros = MacroCalculator.CalculateDaily(_profile);
            int children = FamilyHelper.ChildCount(_profile.Family);
            SummaryLabel.Text = $"{_profile.PeopleCount} чел." +
                (children > 0 ? $" (детей: {children})" : "") +
                $" · {macros.Calories:F0} ккал/день на всех";
        }

        private async void OnAddMemberClicked(object sender, EventArgs e)
        {
            if (_profile.Family.Count >= 6)
            {
                StatusLabel.Text = "Максимум 6 человек";
                return;
            }

            var m = new FamilyMember
            {
                Name = "",
                IsChild = false,
                Age = 30,
                WeightKg = 65,
                HeightCm = 170,
                Gender = Gender.Female,
                Activity = ActivityLevel.Moderate,
                Goal = Goal.Maintain,
                Taste = new TasteProfile()
            };

            bool added = await EditData(m, true);
            if (!added) return;

            _profile.Family.Add(m);
            await SaveAsync();
            Render();

            await EditAllergies(m);
            await EditTaste(m);
            await SaveAsync();
            RefreshCard(m.Id);
            StatusLabel.Text = "✅ " + m.DisplayName + " добавлен";
        }

        private async System.Threading.Tasks.Task<bool> EditData(FamilyMember m, bool isNew = false)
        {
            try
            {
                string name = await DisplayPromptAsync("Имя", "Как зовут?",
                    initialValue: m.Name, accept: "Далее", cancel: "Отмена", maxLength: 20);
                if (name == null) return false;
                m.Name = name.Trim();

                string type = await DisplayActionSheet("Кто это?", "Отмена", null,
                    "👶 Ребёнок (до 18 лет)", "🧑 Взрослый");
                if (type == null || type == "Отмена") return false;
                m.IsChild = type.StartsWith("👶");

                string ageStr = await DisplayPromptAsync("Возраст", "Сколько лет?",
                    initialValue: m.Age.ToString(), keyboard: Keyboard.Numeric,
                    accept: "Далее", cancel: "Отмена");
                if (ageStr == null) return false;
                int age;
                if (!int.TryParse(ageStr, out age) || age < 1 || age > 100)
                {
                    await DisplayAlert("Ошибка", "Возраст от 1 до 100", "OK");
                    return false;
                }
                m.Age = age;
                if (age < 18) m.IsChild = true;

                string wStr = await DisplayPromptAsync("Вес", "Вес в кг",
                    initialValue: m.WeightKg.ToString("F0"), keyboard: Keyboard.Numeric,
                    accept: "Далее", cancel: "Отмена");
                if (wStr == null) return false;
                double w;
                if (!double.TryParse(wStr.Replace(',', '.'), NumberStyles.Any,
                    CultureInfo.InvariantCulture, out w) || w < 5 || w > 300)
                {
                    await DisplayAlert("Ошибка", "Вес от 5 до 300 кг", "OK");
                    return false;
                }
                m.WeightKg = w;

                string hStr = await DisplayPromptAsync("Рост", "Рост в см",
                    initialValue: m.HeightCm.ToString("F0"), keyboard: Keyboard.Numeric,
                    accept: "Далее", cancel: "Отмена");
                if (hStr == null) return false;
                double h;
                if (!double.TryParse(hStr.Replace(',', '.'), NumberStyles.Any,
                    CultureInfo.InvariantCulture, out h) || h < 50 || h > 250)
                {
                    await DisplayAlert("Ошибка", "Рост от 50 до 250 см", "OK");
                    return false;
                }
                m.HeightCm = h;

                string gender = await DisplayActionSheet("Пол", "Отмена", null, "Мужской", "Женский");
                if (gender == null || gender == "Отмена") return false;
                m.Gender = gender == "Мужской" ? Gender.Male : Gender.Female;

                string act = await DisplayActionSheet("Активность", "Отмена", null,
                    "Сидячий образ жизни", "Лёгкая активность", "Средняя активность",
                    "Высокая активность", "Очень высокая");
                if (act == null || act == "Отмена") return false;
                if (act.StartsWith("Сидячий")) m.Activity = ActivityLevel.Sedentary;
                else if (act.StartsWith("Лёгкая")) m.Activity = ActivityLevel.Light;
                else if (act.StartsWith("Средняя")) m.Activity = ActivityLevel.Moderate;
                else if (act.StartsWith("Высокая")) m.Activity = ActivityLevel.Active;
                else m.Activity = ActivityLevel.VeryActive;

                if (m.IsChild) m.Goal = Goal.Maintain;
                else
                {
                    string goal = await DisplayActionSheet("Цель", "Отмена", null,
                        "Похудение", "Поддержание веса", "Набор массы");
                    if (goal == null || goal == "Отмена") return false;
                    if (goal == "Похудение") m.Goal = Goal.LoseWeight;
                    else if (goal == "Набор массы") m.Goal = Goal.GainWeight;
                    else m.Goal = Goal.Maintain;
                }

                if (!isNew)
                {
                    if (m.IsPrimary) _profile.SyncFromPrimary();
                    await SaveAsync();
                    RefreshCard(m.Id);
                }
                return true;
            }
            catch (Exception ex)
            {
                StatusLabel.Text = AppTexts.HumanError(ex);
                return false;
            }
        }

        private async System.Threading.Tasks.Task EditAllergies(FamilyMember m)
        {
            if (m.Allergies == null) m.Allergies = new List<AllergyType>();

            while (true)
            {
                string current = m.Allergies.Count > 0
                    ? "Отмечено: " + string.Join(", ", m.Allergies.Select(a => AllergyInfo.GetTitle(a)))
                    : "Аллергии не отмечены";

                var options = new List<string>();
                foreach (var a in AllergyInfo.GetAll())
                {
                    bool on = m.Allergies.Contains(a);
                    options.Add((on ? "✓ " : "　") + AllergyInfo.GetIcon(a) + " " + AllergyInfo.GetTitle(a));
                }
                options.Add("✅ Готово");

                string picked = await DisplayActionSheet(
                    "Аллергии: " + m.DisplayName + "\n" + current,
                    "Готово", null, options.ToArray());

                if (picked == null || picked == "Готово" || picked.StartsWith("✅")) break;

                foreach (var a in AllergyInfo.GetAll())
                {
                    if (picked.Contains(AllergyInfo.GetTitle(a)))
                    {
                        if (m.Allergies.Contains(a)) m.Allergies.Remove(a);
                        else m.Allergies.Add(a);
                        break;
                    }
                }
            }

            if (m.IsPrimary) _profile.SyncFromPrimary();
            await SaveAsync();
            Render();
        }

        // РЕДАКТИРОВАНИЕ ВКУСОВ через ActionSheet
        private async System.Threading.Tasks.Task EditTaste(FamilyMember m)
        {
            if (m.Taste == null) m.Taste = new TasteProfile();
            if (m.Taste.LikedCategories == null) m.Taste.LikedCategories = new List<DishCategory>();
            if (m.Taste.DislikedCategories == null) m.Taste.DislikedCategories = new List<DishCategory>();

            string section = await DisplayActionSheet(
                "Вкусы: " + m.DisplayName, "Отмена", null,
                "😋 Что любит", "🚫 Что не ест");

            if (section == null || section == "Отмена") return;
            bool editLiked = section.StartsWith("😋");

            while (true)
            {
                var list = editLiked ? m.Taste.LikedCategories : m.Taste.DislikedCategories;
                string current = list.Count > 0
                    ? "Отмечено: " + string.Join(", ", list.Select(c => DishCategories.Title(c)))
                    : "Ничего не отмечено";

                var options = new List<string>();
                foreach (var c in DishCategories.All())
                {
                    bool on = list.Contains(c);
                    options.Add((on ? "✓ " : "　") + DishCategories.Icon(c) + " " + DishCategories.Title(c));
                }
                options.Add("✅ Готово");

                string picked = await DisplayActionSheet(
                    (editLiked ? "Любит: " : "Не ест: ") + m.DisplayName + "\n" + current,
                    "Готово", null, options.ToArray());

                if (picked == null || picked == "Готово" || picked.StartsWith("✅")) break;

                foreach (var c in DishCategories.All())
                {
                    if (picked.Contains(DishCategories.Title(c)))
                    {
                        if (list.Contains(c)) list.Remove(c);
                        else
                        {
                            list.Add(c);
                            // взаимоисключение
                            var other = editLiked ? m.Taste.DislikedCategories : m.Taste.LikedCategories;
                            if (other.Contains(c)) other.Remove(c);
                        }
                        break;
                    }
                }
            }

            m.Taste.SurveyCompleted = true;
            if (m.IsPrimary) _profile.Taste = m.Taste;
            await SaveAsync();
            RefreshCard(m.Id);
        }

        private async System.Threading.Tasks.Task SaveAsync()
        {
            _profile.SyncFromPrimary();
            await _storage.SaveProfileAsync(_profile);
        }
    }
}