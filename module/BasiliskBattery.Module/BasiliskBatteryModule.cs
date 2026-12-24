using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SwissTechKnife.Sdk;

namespace BasiliskBattery.Module
{
    /// <summary>
    /// SwissTechKnife entry point (<c>"activation": "startup"</c>): reads the mouse in the background and draws the level
    /// in the module's notification-area icon.
    /// </summary>
    public sealed class BasiliskBatteryModule : IBackgroundModule, IModuleTrayIcon, IModuleTrayMenu
    {
        private readonly BatteryState _state = new BatteryState();
        private IModuleContext _context;
        private MouseMonitor _monitor;
        private string _drawn;

        public event EventHandler TrayIconChanged;

        public string TrayToolTip => Texts.ToolTip(_state);

        public void Initialize(IModuleContext context)
        {
            _context = context;
            Strings.UseHostLanguage(context.DataDirectory);
        }

        public void Start()
        {
            if (_monitor != null)
            {
                return;
            }
            var monitor = new MouseMonitor(_context.Dispatcher, _context.Log, OnReading);
            _monitor = monitor;
            monitor.Start();
        }

        public void Stop()
        {
            MouseMonitor monitor = _monitor;
            _monitor = null;
            monitor?.Dispose();
        }

        public FrameworkElement CreateView()
        {
            Strings.UseHostLanguage(_context.DataDirectory);
            return new ModulePage(_state, () => _monitor?.Refresh());
        }

        public ImageSource CreateTrayImage(int size)
        {
            Reading stale = _state.Stale;
            return stale != null
                ? BatteryIcon.Render(stale.Percent, false, size, stale: true)
                : BatteryIcon.Render(_state.Current.Percent, _state.Current.IsCharging, size);
        }

        public IEnumerable<Control> CreateTrayMenuItems()
        {
            Strings.UseHostLanguage(_context.DataDirectory);
            Reading reading = _state.Current;
            string status = Strings.Get(Texts.StatusKey(reading));
            var level = new MenuItem { Header = reading.Status == ReadStatus.Ok ? reading.Percent + "% · " + status : _state.Stale != null ? status + " · " + Texts.Level(_state) : status, IsEnabled = false };
            var refresh = new MenuItem { Header = Strings.Get("Refresh") };
            Ui.SetIcon(refresh, "\uE72C");
            refresh.Click += (s, e) => _monitor?.Refresh();
            return new Control[] { level, refresh };
        }

        public void Dispose() => Stop();

        private void OnReading(Reading reading)
        {
            // A reading that was on its way when the module stopped.
            if (_monitor == null)
            {
                return;
            }
            _state.Apply(reading, DateTime.Now);
            // The shell icon is redrawn only when it would look or read differently.
            string look = TrayToolTip;
            if (look != _drawn)
            {
                _drawn = look;
                TrayIconChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
