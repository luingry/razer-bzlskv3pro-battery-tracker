using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace BasiliskBattery.Module
{
    /// <summary>
    /// The live notification-area icon: the look of src/icon.cpp (the level inside a battery; a check at 100%; gray with
    /// "?" when unavailable), plus a bolt while charging and the last known level in gray while the mouse does not answer. These are the product's icon colors, not UI theme colors.
    /// </summary>
    internal static class BatteryIcon
    {
        private static readonly Brush Ink = Frozen(0x0F, 0x18, 0x0E);
        private static readonly Brush Green = Frozen(0x44, 0xD6, 0x2C);
        private static readonly Brush Yellow = Frozen(0xFF, 0xCD, 0x35);
        private static readonly Brush Red = Frozen(0xFF, 0x4C, 0x4C);
        private static readonly Brush Gray = Frozen(0xA3, 0xAB, 0xB4);
        private static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
        // On a 16-unit canvas, like everything below.
        private static readonly Geometry Bolt = FrozenPath("M13.7,3.2 L10.6,8.9 L12.6,8.9 L11.9,13.4 L15.4,7.3 L13.3,7.3 L14.5,3.2 Z");

        public static ImageSource Render(int percent, bool charging, int size, bool stale = false)
        {
            Tone tone = stale ? Tone.Unavailable : Protocol.ToneOf(percent);
            Brush fill = tone == Tone.High ? Green : tone == Tone.Medium ? Yellow : tone == Tone.Low ? Red : Gray;
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.PushTransform(new ScaleTransform(size / 16.0, size / 16.0));
                dc.DrawRoundedRectangle(fill, null, new Rect(0.5, 2, 13.5, 12), 1.6, 1.6);
                dc.DrawRectangle(fill, null, new Rect(13.5, 6, 2, 4));
                if (percent == 100)
                {
                    var pen = new Pen(Ink, 2) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
                    dc.DrawGeometry(null, pen, Geometry.Parse(charging ? "M2.8,8 L5,10.2 L9,5.6" : "M4,8 L6.3,10.3 L11,5.4"));
                }
                else
                {
                    var text = new FormattedText(percent < 0 ? "?" : percent.ToString(CultureInfo.InvariantCulture),
                        CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Face, charging ? 8.6 : 10, Ink, 1);
                    Geometry digits = text.BuildGeometry(new Point());
                    Rect box = digits.Bounds;
                    // Centered by its ink, not by its line box; smaller while charging, to leave the right end to the bolt.
                    double x = (charging ? 5.6 : 7.25) - (box.X + box.Width / 2);
                    double y = 8 - (box.Y + box.Height / 2);
                    dc.PushTransform(new TranslateTransform(x, y));
                    dc.DrawGeometry(Ink, null, digits);
                    dc.Pop();
                }
                if (charging && percent >= 0)
                {
                    dc.DrawGeometry(Ink, new Pen(Ink, 1.5) { LineJoin = PenLineJoin.Round }, Bolt);
                    dc.DrawGeometry(Brushes.White, null, Bolt);
                }
                dc.Pop();
            }
            var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }

        private static Brush Frozen(byte r, byte g, byte b)
        {
            var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
            brush.Freeze();
            return brush;
        }

        private static Geometry FrozenPath(string data)
        {
            Geometry geometry = Geometry.Parse(data);
            geometry.Freeze();
            return geometry;
        }
    }
}
