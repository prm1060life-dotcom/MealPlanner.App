using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using MealPlanner.App.Services;
using MealPlanner.Core;
using MealPlanner.Services;

namespace MealPlanner.App.Controls
{
    public class MealCardCallbacks
    {
        public Action<int> RebuildMeal { get; set; }
        public Action<int, int> ReplaceDish { get; set; }
        public Action<int, int> ToggleFavorite { get; set; }
        public Action<int, int> OpenRecipe { get; set; }
        public Action<int> ShowPrice { get; set; }
        public Action<int, int> ToggleCooked { get; set; }
        public Action<int, int> ShowPortions { get; set; }
        public Action<int, int> ShowDishMenu { get; set; }
    }

    public static class MealCardBuilder
    {
        private static bool Dark { get { return ThemeHelper.IsDark; } }

        private static Color C(string light, string dark)
        {
            return Color.FromArgb(Dark ? dark : light);
        }

        public static View Build(DayPlan day, int mealIndex, UserProfile profile,
            PriceService prices, MealCardCallbacks cb)
        {
            var meal = day.Meals[mealIndex];
            var mp = prices.MealPrice(meal);
            bool hasFamily = profile.PeopleCount > 1;

            var card = new Border
            {
                BackgroundColor = ThemeHelper.Surface,
                StrokeThickness = 0,
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 10),
                HorizontalOptions = LayoutOptions.Fill,
                StrokeShape = new RoundRectangle { CornerRadius = 16 }
            };

            var layout = new VerticalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.Fill };

            var head = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 4
            };

            var headText = new VerticalStackLayout
            {
                Spacing = 0,
                HorizontalOptions = LayoutOptions.Start,
                VerticalOptions = LayoutOptions.Center
            };
            headText.Children.Add(new Label
            {
                Text = meal.MealName,
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = ThemeHelper.Primary,
                HorizontalOptions = LayoutOptions.Start
            });
            headText.Children.Add(new Label
            {
                Text = $"{meal.Calories:F0} из {meal.TargetCalories:F0} ккал · {mp.Text}",
                FontSize = 11,
                TextColor = ThemeHelper.TextMuted,
                HorizontalOptions = LayoutOptions.Start
            });
            head.Children.Add(headText);

            int mi = mealIndex;
            if (hasFamily)
            {
                var peopleBtn = IconBtn("👥", ThemeHelper.Primary);
                peopleBtn.Clicked += (s, e) => { if (cb.ShowPortions != null) cb.ShowPortions(mi, -1); };
                Grid.SetColumn(peopleBtn, 1);
                head.Children.Add(peopleBtn);
            }

            var priceBtn = IconBtn("💰", ThemeHelper.Text);
            priceBtn.Clicked += (s, e) => { if (cb.ShowPrice != null) cb.ShowPrice(mi); };
            Grid.SetColumn(priceBtn, 2);
            head.Children.Add(priceBtn);

            var rebuildBtn = IconBtn("🔄", ThemeHelper.Text);
            rebuildBtn.Clicked += (s, e) => { if (cb.RebuildMeal != null) cb.RebuildMeal(mi); };
            Grid.SetColumn(rebuildBtn, 3);
            head.Children.Add(rebuildBtn);

            layout.Children.Add(head);

            if (hasFamily)
                layout.Children.Add(BuildFamilyStrip(meal, profile));

            for (int d = 0; d < meal.Dishes.Count; d++)
                layout.Children.Add(BuildDish(day, mealIndex, d, profile, prices, cb));

            card.Content = layout;
            return card;
        }

        private static View BuildFamilyStrip(PlannedMeal meal, UserProfile profile)
        {
            var split = PortionSplitter.SplitMeal(meal, profile);
            if (!split.HasFamily) return new Label { Text = "", HeightRequest = 0 };

            var box = new Border
            {
                BackgroundColor = ThemeHelper.SurfaceAlt,
                StrokeThickness = 0,
                Padding = new Thickness(10, 6),
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                HorizontalOptions = LayoutOptions.Fill
            };

            var wrap = new HorizontalStackLayout { Spacing = 10, HorizontalOptions = LayoutOptions.Start };
            foreach (var mt in split.Members)
            {
                var chip = new VerticalStackLayout { Spacing = 0 };
                chip.Children.Add(new Label
                {
                    Text = mt.Icon + " " + mt.MemberName,
                    FontSize = 10,
                    TextColor = ThemeHelper.TextMuted,
                    HorizontalOptions = LayoutOptions.Start
                });
                chip.Children.Add(new Label
                {
                    Text = mt.Calories.ToString("F0") + " ккал",
                    FontSize = 12,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = ThemeHelper.Text,
                    HorizontalOptions = LayoutOptions.Start
                });
                wrap.Children.Add(chip);
            }
            box.Content = wrap;
            return box;
        }

        private static View BuildDish(DayPlan day, int mealIndex, int dishIndex,
            UserProfile profile, PriceService prices, MealCardCallbacks cb)
        {
            var meal = day.Meals[mealIndex];
            var dish = meal.Dishes[dishIndex];
            var r = dish.Recipe;
            if (r == null) return new Label { Text = "—" };

            var dp = prices.DishPrice(dish);
            bool isFav = profile.IsFavorite(r.Id);
            var cooked = CookingHelper.Find(profile.CookedHistory, r.Id, day.Date);
            bool isCooked = cooked != null;
            bool hasFamily = profile.PeopleCount > 1;

            var container = new VerticalStackLayout
            {
                Spacing = 5,
                Padding = new Thickness(0, 4),
                HorizontalOptions = LayoutOptions.Fill
            };

            var row = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection {
                    new ColumnDefinition(new GridLength(56)),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 10
            };

            row.Children.Add(BuildImage(r, isCooked));

            double totalPortions = hasFamily
                ? PortionSplitter.TotalPortionsToCook(dish, profile)
                : dish.Portion;
            string portionText = Math.Abs(totalPortions - 1.0) > 0.01
                ? " (" + totalPortions.ToString("0.##") + " пор.)" : "";

            var info = new VerticalStackLayout
            {
                Spacing = 2,
                HorizontalOptions = LayoutOptions.Start,
                VerticalOptions = LayoutOptions.Center
            };
            info.Children.Add(new Label
            {
                Text = (isCooked ? "✓ " : "") + r.Title + portionText,
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 2,
                TextColor = isCooked ? ThemeHelper.Primary : ThemeHelper.Text,
                HorizontalOptions = LayoutOptions.Start
            });

            string meta = $"{dish.Calories:F0} ккал · {dp.Text}";
            if (r.CookTimeMinutes > 0) meta += $" · {r.CookTimeMinutes} мин";
            if (isCooked) meta += $" · 🍳 {cooked.PortionsText}";
            info.Children.Add(new Label
            {
                Text = meta,
                FontSize = 11,
                TextColor = ThemeHelper.TextMuted,
                HorizontalOptions = LayoutOptions.Start
            });

            var chips = new HorizontalStackLayout { Spacing = 4, HorizontalOptions = LayoutOptions.Start };
            chips.Children.Add(Chip("Б " + dish.Proteins.ToString("F0"),
                ThemeColors.ProteinTextLight, ThemeColors.ProteinTextDark,
                ThemeColors.ProteinBgLight, ThemeColors.ProteinBgDark));
            chips.Children.Add(Chip("Ж " + dish.Fats.ToString("F0"),
                ThemeColors.FatTextLight, ThemeColors.FatTextDark,
                ThemeColors.FatBgLight, ThemeColors.FatBgDark));
            chips.Children.Add(Chip("У " + dish.Carbs.ToString("F0"),
                ThemeColors.CarbTextLight, ThemeColors.CarbTextDark,
                ThemeColors.CarbBgLight, ThemeColors.CarbBgDark));
            info.Children.Add(chips);

            Grid.SetColumn(info, 1);
            row.Children.Add(info);

            var actions = new VerticalStackLayout
            {
                Spacing = 2,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.End
            };
            int mi = mealIndex, di = dishIndex;

            var cookBtn = IconBtn(isCooked ? "✅" : "🍳",
                isCooked ? ThemeHelper.Primary : ThemeHelper.Text);
            cookBtn.Clicked += (s, e) => { if (cb.ToggleCooked != null) cb.ToggleCooked(mi, di); };
            actions.Children.Add(cookBtn);

            var heart = IconBtn(isFav ? "❤️" : "🤍",
                isFav ? C(ThemeColors.HeartFilledLight, ThemeColors.HeartFilledDark)
                      : C(ThemeColors.HeartEmptyLight, ThemeColors.HeartEmptyDark));
            heart.Clicked += (s, e) => { if (cb.ToggleFavorite != null) cb.ToggleFavorite(mi, di); };
            actions.Children.Add(heart);

            var repl = IconBtn("🔄", ThemeHelper.Text);
            repl.Clicked += (s, e) => { if (cb.ReplaceDish != null) cb.ReplaceDish(mi, di); };
            actions.Children.Add(repl);

            Grid.SetColumn(actions, 2);
            row.Children.Add(actions);

            container.Children.Add(row);

            if (hasFamily)
                container.Children.Add(BuildDishPortions(dish, profile, mi, di, cb));

            LongPressHelper.Attach(row,
                () => { if (cb.OpenRecipe != null) cb.OpenRecipe(mi, di); },
                () => { if (cb.ShowDishMenu != null) cb.ShowDishMenu(mi, di); });

            return container;
        }

        private static View BuildDishPortions(MealDish dish, UserProfile profile,
            int mealIndex, int dishIndex, MealCardCallbacks cb)
        {
            var parts = PortionSplitter.SplitDish(dish, profile);
            if (parts.Count <= 1) return new Label { Text = "", HeightRequest = 0 };

            var wrap = new HorizontalStackLayout
            {
                Spacing = 6,
                HorizontalOptions = LayoutOptions.Start,
                Margin = new Thickness(66, 0, 0, 0)
            };
            foreach (var p in parts)
            {
                var chip = new Border
                {
                    BackgroundColor = ThemeHelper.SurfaceAlt,
                    StrokeThickness = 0,
                    Padding = new Thickness(7, 3),
                    StrokeShape = new RoundRectangle { CornerRadius = 7 },
                    Content = new Label
                    {
                        Text = p.Icon + " " + p.Portions.ToString("0.##"),
                        FontSize = 11,
                        FontAttributes = FontAttributes.Bold,
                        TextColor = ThemeHelper.Text
                    }
                };
                wrap.Children.Add(chip);
            }

            int mi = mealIndex, di = dishIndex;
            var detailBtn = new Button
            {
                Text = "детали",
                FontSize = 10,
                HeightRequest = 24,
                Padding = new Thickness(8, 0),
                CornerRadius = 7,
                BackgroundColor = Colors.Transparent,
                TextColor = ThemeHelper.Primary
            };
            detailBtn.Clicked += (s, e) => { if (cb.ShowPortions != null) cb.ShowPortions(mi, di); };
            wrap.Children.Add(detailBtn);
            return wrap;
        }

        private static View BuildImage(Recipe r, bool cooked)
        {
            var frame = new Border
            {
                WidthRequest = 56,
                HeightRequest = 56,
                StrokeThickness = cooked ? 2 : 0,
                Stroke = cooked ? ThemeHelper.Primary : null,
                BackgroundColor = C(DishVisuals.BgLight(r.Title), DishVisuals.BgDark(r.Title)),
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                HorizontalOptions = LayoutOptions.Start,
                VerticalOptions = LayoutOptions.Center,
                Opacity = cooked ? 0.75 : 1.0
            };

            string iconFile = DishVisuals.Icon(r.Title);
            View baseView;
            if (!string.IsNullOrEmpty(iconFile))
            {
                baseView = new Image
                {
                    Source = ImageSource.FromFile(iconFile),
                    Aspect = Aspect.AspectFill,
                    WidthRequest = 56,
                    HeightRequest = 56
                };
            }
            else
            {
                baseView = EmojiLabel(r);
            }

            Uri uri;
            if (!string.IsNullOrEmpty(r.ImageUrl) &&
                Uri.TryCreate(r.ImageUrl, UriKind.Absolute, out uri))
            {
                var grid = new Grid { WidthRequest = 56, HeightRequest = 56 };
                grid.Children.Add(baseView);
                grid.Children.Add(new Image
                {
                    Source = ImageSource.FromUri(uri),
                    Aspect = Aspect.AspectFill,
                    WidthRequest = 56,
                    HeightRequest = 56
                });
                frame.Content = grid;
            }
            else
            {
                frame.Content = baseView;
            }
            return frame;
        }

        private static Label EmojiLabel(Recipe r)
        {
            return new Label
            {
                Text = DishVisuals.Emoji(r.Title),
                FontSize = 26,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };
        }

        public static Button IconBtn(string text, Color color)
        {
            return new Button
            {
                Text = text,
                WidthRequest = 40,
                HeightRequest = 36,
                MinimumWidthRequest = 40,
                MinimumHeightRequest = 36,
                Padding = new Thickness(0),
                FontSize = 15,
                CornerRadius = 9,
                BackgroundColor = ThemeHelper.SurfaceAlt,
                TextColor = color,
                HorizontalOptions = LayoutOptions.End
            };
        }

        public static View Chip(string text, string tl, string td, string bl, string bd)
        {
            return new Border
            {
                BackgroundColor = C(bl, bd),
                StrokeThickness = 0,
                Padding = new Thickness(7, 2),
                StrokeShape = new RoundRectangle { CornerRadius = 7 },
                Content = new Label
                {
                    Text = text,
                    FontSize = 11,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = C(tl, td)
                }
            };
        }
    }
}