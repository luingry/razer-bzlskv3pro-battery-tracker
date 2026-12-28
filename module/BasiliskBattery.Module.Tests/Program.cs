using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SwissTechKnife.Sdk;

namespace BasiliskBattery.Module.Tests
{
    /// <summary>
    /// (no arguments)      protocol, state, texts, icon and page tests; no hardware needed
    /// --diagnose          one real reading of the connected mouse; exit code 0 = valid, 1 = unavailable
    /// --render &lt;folder&gt;   icons and page states as PNG, for visual review
    /// </summary>
    internal static class Program
    {
        private static int _failed;

        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--diagnose")
            {
                using (var stop = new ManualResetEvent(false))
                {
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    Reading r = new RazerMouse().Read(stop);
                    Console.WriteLine($"{r.Status} {r.Percent}% charging={r.Charging?.ToString() ?? "unknown"} pid={r.ProductId:X4} error={r.Error} in {watch.ElapsedMilliseconds} ms");
                    return r.Status == ReadStatus.Ok ? 0 : 1;
                }
            }

            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/SwissTechKnife.Sdk;component/Theme/Theme.xaml") });
            if (args.Length == 2 && args[0] == "--render")
            {
                Render(args[1]);
                return 0;
            }

            Run("Protocol frames, validates and rejects like src/protocol.h", ProtocolRules);
            Run("Level history keeps the last change and the last valid reading", History);
            Run("Every text exists in both languages and tooltips fit 63 characters", TextsFit);
            Run("Icon differs by level, charging and availability at every size", Icons);
            Run("Page shows every state", Pages);
            Run("Module starts, stops and leaves nothing running", Lifecycle);
            Run("The standalone app is recognized even when its mutex may not be opened", Standalone);
            Console.WriteLine(_failed == 0 ? "Module tests: passed" : "Module tests: FAILED");
            return _failed == 0 ? 0 : 1;
        }

        private static void ProtocolRules()
        {
            Check(Protocol.FeatureLength(90, 0) && Protocol.FeatureLength(91, 0) && !Protocol.FeatureLength(89, 0) && !Protocol.FeatureLength(90, 1), "report length");
            byte[] p = Protocol.Request(Protocol.Battery);
            Check(p.Length == 91 && p[2] == 0x1f && p[89] == 0x85, "request framing");
            Check(!Protocol.Valid(p, Protocol.Battery), "a request is not an answer");
            // Captured from a V3 Pro 35K (1532:00CD) on 2026-12-24: 0x40 = 25%.
            p[1] = 2; p[10] = 0x40; p[89] = Protocol.Checksum(p);
            Check(Protocol.Valid(p, Protocol.Battery) && Protocol.Percent(p[10]) == 25, "real answer");
            Check(!Protocol.Valid(p, Protocol.Charging), "answer to another command");
            p[10] ^= 1;
            Check(!Protocol.Valid(p, Protocol.Battery), "corrupt payload");
            p[10] ^= 1; p[1] = 4;
            Check(!Protocol.Valid(p, Protocol.Battery), "mouse asleep");
            Check(Protocol.Percent(0) == 0 && Protocol.Percent(128) == 50 && Protocol.Percent(255) == 100, "percent");
            Check(Enumerable.Range(1, 255).All(i => Protocol.Percent((byte)i) >= Protocol.Percent((byte)(i - 1))), "monotonic");
            Check(Protocol.ToneOf(-1) == Tone.Unavailable && Protocol.ToneOf(24) == Tone.Low && Protocol.ToneOf(25) == Tone.Medium && Protocol.ToneOf(49) == Tone.Medium && Protocol.ToneOf(50) == Tone.High, "tones");
            Check(new ushort[] { 0xaa, 0xab, 0xcc, 0xcd }.All(Protocol.Supported) && !Protocol.Supported(0x99), "devices");
        }

        private static void Standalone()
        {
            // Names of their own, so an app running on this PC does not matter.
            string name = @"Local\BasiliskBattery.Tests." + Guid.NewGuid().ToString("N");
            Check(!StandaloneApp.IsHeld(name), "no app");
            using (new Mutex(false, name)) Check(StandaloneApp.IsHeld(name), "app with the same rights");

            var denied = new MutexSecurity();
            denied.AddAccessRule(new MutexAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null), MutexRights.FullControl, AccessControlType.Deny));
            using (new Mutex(false, name + ".denied", out _, denied)) Check(StandaloneApp.IsHeld(name + ".denied"), "app with other rights");
        }

        private static void History()
        {
            var state = new BatteryState();
            DateTime t = DateTime.Today;
            state.Apply(Ok(25, false), t);
            Check(state.PreviousPercent == -1 && state.LevelSince == t, "first reading");
            state.Apply(Ok(25, true), t.AddMinutes(5));
            Check(state.LevelSince == t && state.LastGoodAt == t.AddMinutes(5), "same level keeps its start");
            state.Apply(Ok(26, true), t.AddMinutes(9));
            Check(state.PreviousPercent == 25 && state.LevelSince == t.AddMinutes(9), "level change");
            state.Apply(new Reading(ReadStatus.NoAnswer), t.AddMinutes(10));
            Check(state.Stale?.Percent == 26, "a silent mouse keeps its last level, marked as old");
            Check(state.Current.Percent == -1 && state.LastGood.Percent == 26 && state.LastGoodAt == t.AddMinutes(9), "a failure never passes for a level");
            state.Apply(new Reading(ReadStatus.NotFound), t.AddMinutes(11));
            Check(state.Stale == null, "no mouse, no level");
        }

        private static IEnumerable<Reading> States()
        {
            yield return new Reading(ReadStatus.Searching);
            yield return new Reading(ReadStatus.NoAnswer, pid: 0xcd);
            yield return new Reading(ReadStatus.NotFound);
            foreach (ushort pid in new ushort[] { 0xcc, 0xcd })
            {
                yield return new Reading(ReadStatus.Ok, 25, false, pid);
                yield return new Reading(ReadStatus.Ok, 62, true, pid);
                yield return new Reading(ReadStatus.Ok, 62, null, pid);
                yield return new Reading(ReadStatus.Ok, 100, true, pid);
            }
        }

        private static void TextsFit()
        {
            Check(Strings.En.Keys.OrderBy(k => k).SequenceEqual(Strings.Pt.Keys.OrderBy(k => k)), "same keys");
            foreach (string language in new[] { "en", "pt-BR" })
            {
                Strings.SetLanguage(language);
                foreach (Reading r in States())
                {
                    foreach (bool before in new[] { false, true })
                    {
                        var state = new BatteryState();
                        if (before) state.Apply(Ok(99, false), new DateTime(2026, 12, 23, 22, 22, 0));
                        state.Apply(r, DateTime.Now);
                        Check(Texts.ToolTip(state).Length <= 63, language + " tooltip too long: " + Texts.ToolTip(state));
                    }
                    Check(Strings.Get(Texts.HintKey(r)) != Texts.HintKey(r), "missing " + Texts.HintKey(r));
                    Check(Strings.Get(Texts.StatusKey(r)) != Texts.StatusKey(r) || language == "en", "missing " + Texts.StatusKey(r));
                }
            }
            Strings.SetLanguage("en");
        }

        private static void Icons()
        {
            foreach (int size in new[] { 16, 20, 24, 32, 48 })
            {
                var looks = new HashSet<string>();
                foreach (var look in new[] { (-1, false), (9, false), (24, false), (25, false), (25, true), (50, false), (99, true), (100, false), (100, true) })
                {
                    var image = (BitmapSource)BatteryIcon.Render(look.Item1, look.Item2, size);
                    Check(image.PixelWidth == size && image.PixelHeight == size, "size");
                    var pixels = new byte[size * size * 4];
                    image.CopyPixels(pixels, size * 4, 0);
                    Check(looks.Add(Convert.ToBase64String(pixels)), $"{look} at {size} looks like another state");
                }
                var stale = new byte[size * size * 4];
                ((BitmapSource)BatteryIcon.Render(25, false, size, stale: true)).CopyPixels(stale, size * 4, 0);
                Check(looks.Add(Convert.ToBase64String(stale)), "a stale level looks current at " + size);
            }
        }

        private static void Pages()
        {
            foreach (Reading r in States())
            {
                var state = new BatteryState();
                state.Apply(r, DateTime.Now);
                var page = new ModulePage(state, () => { });
                Layout(page, 900, 600);
                Check(page.StatusText.Text == Strings.Get(Texts.StatusKey(r)), "status of " + r.Status);
                Check(page.Percent.Text == (r.Status == ReadStatus.Ok ? r.Percent + "%" : "—"), "percent of " + r.Status);
            }
        }

        private static void Lifecycle()
        {
            var context = new FakeContext();
            for (int i = 0; i < 3; i++)
            {
                var module = new BasiliskBatteryModule();
                int raised = 0;
                module.TrayIconChanged += (s, e) => raised++;
                module.Initialize(context);
                module.Start();
                DateTime limit = DateTime.UtcNow.AddSeconds(10);
                while (raised == 0 && DateTime.UtcNow < limit) Pump(50);
                Check(raised > 0, "first reading (any status) updates the icon");
                Check(module.CreateTrayImage(16) != null && module.CreateTrayMenuItems().Count() == 2, "icon and menu");
                module.Stop();
                module.Dispose();
                int after = raised;
                Pump(100);
                Check(raised == after, "nothing arrives after Stop");
            }
        }

        private static void Render(string folder)
        {
            Directory.CreateDirectory(folder);
            var looks = new[] { (-1, false), (0, false), (9, false), (24, false), (25, false), (25, true), (49, true), (50, false), (62, true), (88, false), (99, true), (100, false), (100, true) };
            var sheet = new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(sheet, BitmapScalingMode.NearestNeighbor);
            using (DrawingContext dc = sheet.RenderOpen())
            {
                int row = 0;
                foreach (Color back in new[] { Color.FromRgb(0x1c, 0x1c, 0x1c), Color.FromRgb(0xee, 0xee, 0xee) })
                {
                    foreach (int size in new[] { 16, 24, 32 })
                    {
                        dc.DrawRectangle(new SolidColorBrush(back), null, new Rect(0, row * 76, looks.Length * 76, 76));
                        for (int i = 0; i < looks.Length; i++)
                            dc.DrawImage(BatteryIcon.Render(looks[i].Item1, looks[i].Item2, size), new Rect(i * 76 + 6, row * 76 + 6, 64, 64));
                        row++;
                    }
                }
            }
            Save(sheet, looks.Length * 76, 6 * 76, Path.Combine(folder, "icons.png"));

            Strings.SetLanguage("pt-BR");
            int n = 0;
            foreach (Reading r in States())
            {
                var state = new BatteryState();
                if (r.Status == ReadStatus.NoAnswer) state.Apply(Ok(26, false), DateTime.Now.AddMinutes(-20));
                if (r.Percent == 62) state.Apply(Ok(61, true), DateTime.Now.AddMinutes(-20));
                state.Apply(r, DateTime.Now);
                var page = new ModulePage(state, () => { }) { Background = (Brush)Application.Current.FindResource("Brush.Surface1") };
                Layout(page, 640, 400);
                Save(page, 640, 400, Path.Combine(folder, $"page-{n++:00}-{Texts.StatusKey(r)}.png"));
            }
        }

        private static Reading Ok(int percent, bool charging) => new Reading(ReadStatus.Ok, percent, charging, 0xcd);

        private static void Layout(FrameworkElement element, double width, double height)
        {
            element.Measure(new Size(width, height));
            element.Arrange(new Rect(0, 0, width, height));
            element.UpdateLayout();
            Pump(20);
        }

        private static void Pump(int milliseconds)
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
            timer.Tick += (s, e) => { timer.Stop(); frame.Continue = false; };
            timer.Start();
            Dispatcher.PushFrame(frame);
        }

        private static void Save(Visual visual, int width, int height, string path)
        {
            var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream file = File.Create(path)) encoder.Save(file);
        }

        private static void Check(bool condition, string what)
        {
            if (!condition) throw new Exception(what);
        }

        private static void Run(string name, Action test)
        {
            try { test(); Console.WriteLine("  PASS  " + name); }
            catch (Exception ex) { _failed++; Console.WriteLine("  FAIL  " + name + ": " + ex); }
        }

        private sealed class FakeContext : IModuleContext, IModuleLog
        {
            public string ModuleId => "basilisk-battery";
            public Version ModuleVersion => new Version(1, 0);
            public Version HostVersion => new Version(1, 0);
            public string InstallDirectory => AppDomain.CurrentDomain.BaseDirectory;
            public string DataDirectory => Path.Combine(Path.GetTempPath(), "basilisk-battery-tests", "data", "basilisk-battery");
            public Dispatcher Dispatcher => Dispatcher.CurrentDispatcher;
            public IModuleLog Log => this;
            public void Notify(string message, NotificationKind kind = NotificationKind.Info) { }
            public void ShowModulePage() { }
            public void Info(string message) => Console.WriteLine("        log: " + message);
            public void Warn(string message) => Info(message);
            public void Error(string message, Exception exception = null) => throw new Exception(message, exception);
        }
    }
}
