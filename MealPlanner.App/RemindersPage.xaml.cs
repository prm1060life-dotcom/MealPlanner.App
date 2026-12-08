using System;
using MealPlanner.App.Services;
using MealPlanner.Core;

namespace MealPlanner.App
{
    public partial class RemindersPage : ContentPage
    {
        private readonly ProfileStorage _storage;
        private UserProfile _profile;
        private bool _loading;

        public RemindersPage(ProfileStorage storage)
        {
            InitializeComponent();
            _storage = storage;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            LoadAsync();
            AndroidThemeFix.ApplyToAll(this);
        }

        private TimeSpan GetSelectedTime()
        {
            var t = ReminderTime.Time;
            return t.HasValue ? t.Value : new TimeSpan(20, 0, 0);
        }

        private async void LoadAsync()
        {
            try
            {
                _loading = true;
                _profile = await _storage.LoadProfileAsync() ?? new UserProfile();
                ReminderCheck.IsChecked = _profile.ReminderEnabled;
                ReminderTime.Time = new TimeSpan(_profile.ReminderHour, _profile.ReminderMinute, 0);
                StatusLabel.Text = _profile.ReminderEnabled
                    ? "🔔 Придёт каждый день в " + _profile.ReminderTimeText
                    : "Напоминание выключено";
            }
            catch (Exception ex) { StatusLabel.Text = ex.Message; }
            finally
            {
                _loading = false;
                AndroidThemeFix.ApplyToAll(this);
            }
        }

        private async void OnReminderToggled(object sender, CheckedChangedEventArgs e)
        {
            if (_loading || _profile == null) return;
            try
            {
                _profile.ReminderEnabled = e.Value;
                if (e.Value)
                {
                    var t = GetSelectedTime();
                    _profile.ReminderHour = t.Hours;
                    _profile.ReminderMinute = t.Minutes;
                    bool ok = await ReminderService.EnableAsync(t.Hours, t.Minutes);
                    if (!ok)
                    {
                        _loading = true;
                        ReminderCheck.IsChecked = false;
                        _loading = false;
                        _profile.ReminderEnabled = false;
                        StatusLabel.Text = "⚠️ Разрешите уведомления в настройках телефона";
                        return;
                    }
                    StatusLabel.Text = "🔔 Придёт каждый день в " + _profile.ReminderTimeText;
                }
                else
                {
                    ReminderService.Disable();
                    StatusLabel.Text = "Напоминание выключено";
                }
                await _storage.SaveProfileAsync(_profile);
            }
            catch (Exception ex) { StatusLabel.Text = ex.Message; }
        }

        private async void OnReminderTimeSelected(object sender, TimeChangedEventArgs e)
        {
            if (_loading || _profile == null || !_profile.ReminderEnabled) return;
            try
            {
                var t = GetSelectedTime();
                _profile.ReminderHour = t.Hours;
                _profile.ReminderMinute = t.Minutes;
                await ReminderService.EnableAsync(t.Hours, t.Minutes);
                await _storage.SaveProfileAsync(_profile);
                StatusLabel.Text = "🔔 Время: " + _profile.ReminderTimeText;
            }
            catch (Exception ex) { StatusLabel.Text = ex.Message; }
        }

        private void OnTestClicked(object sender, EventArgs e)
        {
            ReminderService.SendTest();
            StatusLabel.Text = "Тестовое уведомление придёт через 5 секунд";
        }

        private void OnOpenPantryClicked(object sender, EventArgs e)
        {
            RootPage.Go("pantry");
        }
    }
}