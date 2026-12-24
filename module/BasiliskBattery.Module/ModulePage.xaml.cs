using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using SwissTechKnife.Sdk;

namespace BasiliskBattery.Module
{
    internal sealed partial class ModulePage : UserControl, IModuleViewLifecycle
    {
        /// <summary>Held by the standalone app (src/main.cpp) while it runs.</summary>
        private const string StandaloneMutex = @"Local\BasiliskBattery.SingleInstance";

        private readonly BatteryState _state;
        private readonly Action _refresh;

        public ModulePage(BatteryState state, Action refresh)
        {
            _state = state;
            _refresh = refresh;
            InitializeComponent();
            RefreshButton.Content = Strings.Get("Refresh");
            // The page and the state live and die with the module instance, so the handler needs no removal.
            _state.Changed += (s, e) => Render();
            Render();
        }

        public void OnViewShown()
        {
            Render();
            _refresh();
        }

        public void OnViewHidden()
        {
        }

        private void OnRefresh(object sender, RoutedEventArgs e) => _refresh();

        private void Render()
        {
            Reading reading = _state.Current;
            bool ok = reading.Status == ReadStatus.Ok;
            Model.Text = reading.ProductId == 0 ? "Basilisk V3 Pro" : Protocol.Model(reading.ProductId);
            Reading shown = ok ? reading : _state.Stale;
            Percent.Text = shown != null ? shown.Percent + "%" : "—";
            // A level that may be out of date is dimmed, next to its time.
            Percent.Foreground = Brush(ok ? "Brush.Text.Primary" : "Brush.Text.Tertiary");
            StatusText.Text = Strings.Get(Texts.StatusKey(reading));
            Hint.Text = Strings.Get(Texts.HintKey(reading));
            LevelText.Text = Texts.Level(_state);
            LevelText.Visibility = LevelText.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            Connection.Text = Texts.Connection(_state);

            string chip = !ok ? "Warning" : reading.IsCharging || reading.Percent == 100 ? "Success" : null;
            if (reading.Status == ReadStatus.Searching) chip = null;
            Status.Background = Brush(chip == null ? "Brush.Surface4" : "Brush." + chip + ".Soft");
            StatusText.Foreground = Brush(chip == null ? "Brush.Text.Secondary" : "Brush." + chip);

            Tone tone = Protocol.ToneOf(reading.Percent);
            Level.Foreground = Brush(tone == Tone.High ? "Brush.Success" : tone == Tone.Medium ? "Brush.Warning" : tone == Tone.Low ? "Brush.Danger" : "Brush.Text.Tertiary");
            double target = shown?.Percent ?? 0;
            if (IsVisible)
            {
                Level.BeginAnimation(RangeBase.ValueProperty, new DoubleAnimation(target, (Duration)FindResource("Motion.Slow")));
            }
            else
            {
                Level.BeginAnimation(RangeBase.ValueProperty, null);
                Level.Value = target;
            }

            bool standalone = Mutex.TryOpenExisting(StandaloneMutex, out Mutex mutex);
            mutex?.Dispose();
            Standalone.Text = Strings.Get("Standalone");
            Standalone.Visibility = standalone ? Visibility.Visible : Visibility.Collapsed;
        }

        private Brush Brush(string key) => (Brush)FindResource(key);
    }
}
