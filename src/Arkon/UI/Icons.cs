using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Arkon.UI
{
    /// <summary>Draws Arkon's ribbon icons in code, so no image files have to ship.</summary>
    internal static class Icons
    {
        private static readonly Brush Accent = Frozen(new SolidColorBrush(Color.FromRgb(0x2B, 0x6C, 0xB0)));
        private static readonly Brush Light = Frozen(new SolidColorBrush(Colors.White));

        public static ImageSource Create(int size, bool showAll)
        {
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                var s = (double)size;
                var radius = s * 0.18;
                dc.DrawRoundedRectangle(Accent, null, new Rect(0, 0, s, s), radius, radius);

                if (showAll)
                {
                    // Three stacked bars: "all tabs visible".
                    var barHeight = s * 0.14;
                    for (var i = 0; i < 3; i++)
                    {
                        var y = s * (0.22 + i * 0.22);
                        dc.DrawRectangle(Light, null, new Rect(s * 0.2, y, s * 0.6, barHeight));
                    }
                }
                else
                {
                    // An "A" built from two legs and a bar.
                    var pen = new Pen(Light, s * 0.13) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
                    pen.Freeze();
                    var top = new Point(s * 0.5, s * 0.18);
                    dc.DrawLine(pen, top, new Point(s * 0.24, s * 0.82));
                    dc.DrawLine(pen, top, new Point(s * 0.76, s * 0.82));
                    dc.DrawLine(pen, new Point(s * 0.35, s * 0.58), new Point(s * 0.65, s * 0.58));
                }
            }

            var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }

        private static Brush Frozen(SolidColorBrush brush)
        {
            brush.Freeze();
            return brush;
        }
    }
}
