using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace MouseRunner
{
    /// <summary>Rysuje ikonę biegnącej myszki (zwierzątka) – kilka klatek animacji.</summary>
    internal static class IconFactory
    {
        public const int FrameCount = 4;

        public static Bitmap Draw(int size, int frame, bool active)
        {
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                g.ScaleTransform(size / 32f, size / 32f);

                Color body = active ? Color.FromArgb(255, 120, 125, 140) : Color.FromArgb(255, 150, 150, 150);
                Color outline = active ? Color.FromArgb(255, 40, 42, 55) : Color.FromArgb(255, 90, 90, 90);
                Color ear = active ? Color.FromArgb(255, 245, 150, 170) : Color.FromArgb(255, 195, 195, 195);
                float bob = active && (frame % 2 == 1) ? -1f : 0f; // podskok w biegu

                using (var outlinePen = new Pen(outline, 1.6f))
                using (var legPen = new Pen(outline, 2.2f))
                using (var tailPen = new Pen(outline, 1.8f))
                using (var bodyBrush = new SolidBrush(body))
                using (var earBrush = new SolidBrush(ear))
                using (var dark = new SolidBrush(outline))
                {
                    legPen.StartCap = legPen.EndCap = LineCap.Round;
                    tailPen.StartCap = tailPen.EndCap = LineCap.Round;

                    // Linie prędkości
                    if (active)
                    {
                        using (var speed = new Pen(Color.FromArgb(200, 70, 160, 230), 1.6f))
                        {
                            speed.StartCap = speed.EndCap = LineCap.Round;
                            float s = (frame % 2) * 1.5f;
                            g.DrawLine(speed, 0.5f + s, 11f, 4.5f + s, 11f);
                            g.DrawLine(speed, 1.5f - s, 15f, 5f - s, 15f);
                        }
                    }

                    // Nóżki – różne ustawienia w kolejnych klatkach
                    float[][] legs = active ? LegFrames[frame % FrameCount] : LegFrames[0];
                    foreach (var l in legs)
                        g.DrawLine(legPen, l[0], l[1] + bob, l[2], l[3]);

                    // Ogon
                    float wag = active ? (frame % 2 == 0 ? 2f : -1.5f) : 0f;
                    g.DrawBezier(tailPen, 8f, 19f + bob, 4f, 20f + bob, 3f, 13f + wag, 0.8f, 16f + wag);

                    // Tułów i głowa
                    var bodyRect = new RectangleF(6.5f, 11.5f + bob, 17f, 11f);
                    g.FillEllipse(bodyBrush, bodyRect);
                    g.DrawEllipse(outlinePen, bodyRect);

                    using (var head = new GraphicsPath())
                    {
                        head.AddPolygon(new[]
                        {
                            new PointF(18f, 11.5f + bob),
                            new PointF(24f, 11f + bob),
                            new PointF(31f, 17.5f + bob),
                            new PointF(24f, 21.5f + bob),
                            new PointF(18f, 21f + bob)
                        });
                        g.FillPath(bodyBrush, head);
                        g.DrawPath(outlinePen, head);
                    }

                    // Ucho
                    var earRect = new RectangleF(17.5f, 6f + bob, 7.5f, 7.5f);
                    g.FillEllipse(bodyBrush, earRect);
                    g.DrawEllipse(outlinePen, earRect);
                    g.FillEllipse(earBrush, 19.3f, 7.8f + bob, 4f, 4f);

                    // Oko i nosek
                    g.FillEllipse(dark, 24.2f, 14.2f + bob, 2.3f, 2.3f);
                    g.FillEllipse(earBrush, 29.6f, 16.6f + bob, 2.2f, 2.2f);
                }
            }
            return bmp;
        }

        // Każda noga: x1, y1 (przy tułowiu), x2, y2 (stopa)
        private static readonly float[][][] LegFrames =
        {
            new[] { new[] { 10f, 21f, 7f, 28f },  new[] { 19f, 21f, 23f, 28f } },   // rozkrok
            new[] { new[] { 10f, 21f, 10f, 27f }, new[] { 19f, 21f, 19f, 27f } },   // pod tułowiem
            new[] { new[] { 10f, 21f, 14f, 28f }, new[] { 19f, 21f, 16f, 28f } },   // skrzyżowane
            new[] { new[] { 10f, 21f, 10f, 27f }, new[] { 19f, 21f, 19f, 27f } },
        };

        public static Icon CreateIcon(int size, int frame, bool active)
        {
            using (var bmp = Draw(size, frame, active))
            {
                IntPtr h = bmp.GetHicon();
                // Klonujemy, by móc od razu zwolnić uchwyt GDI.
                using (var tmp = Icon.FromHandle(h))
                {
                    var icon = (Icon)tmp.Clone();
                    Native.DestroyIcon(h);
                    return icon;
                }
            }
        }

        /// <summary>Zapisuje wielorozmiarowy plik .ico (wpisy PNG) – ikona pliku .exe.</summary>
        public static void ExportIco(string path)
        {
            int[] sizes = { 16, 24, 32, 48, 64, 256 };
            var pngs = new byte[sizes.Length][];
            for (int i = 0; i < sizes.Length; i++)
            {
                using (var bmp = Draw(sizes[i], 0, true))
                using (var ms = new MemoryStream())
                {
                    bmp.Save(ms, ImageFormat.Png);
                    pngs[i] = ms.ToArray();
                }
            }

            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                w.Write((short)0);            // reserved
                w.Write((short)1);            // typ: ikona
                w.Write((short)sizes.Length); // liczba obrazów
                int offset = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                {
                    byte dim = (byte)(sizes[i] >= 256 ? 0 : sizes[i]);
                    w.Write(dim); w.Write(dim);
                    w.Write((byte)0); w.Write((byte)0);
                    w.Write((short)1); w.Write((short)32);
                    w.Write(pngs[i].Length);
                    w.Write(offset);
                    offset += pngs[i].Length;
                }
                foreach (var p in pngs) w.Write(p);
            }
        }
    }
}
