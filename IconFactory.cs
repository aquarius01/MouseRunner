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

        /// <summary>Czy pasek zadań używa ciemnego motywu (wtedy kontury są jasne).</summary>
        public static bool IsDarkTaskbar()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = key == null ? null : key.GetValue("SystemUsesLightTheme");
                    return v == null || Convert.ToInt32(v) == 0;
                }
            }
            catch { return true; }
        }

        // Rysunek w siatce 32x32 wypełnia cały kwadrat: w zasobniku (16x16 px przy 100%)
        // myszka jest możliwie duża, a grube kontury pozostają czytelne.
        public static Bitmap Draw(int size, int frame, bool active, bool dark)
        {
            var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);
                g.ScaleTransform(size / 32f, size / 32f);

                Color body, outline, ear, eye;
                if (dark)
                {
                    body = active ? Color.FromArgb(255, 125, 132, 155) : Color.FromArgb(255, 95, 95, 95);
                    outline = active ? Color.FromArgb(255, 245, 246, 250) : Color.FromArgb(255, 165, 165, 165);
                    eye = Color.FromArgb(255, 20, 20, 28);
                }
                else
                {
                    body = active ? Color.FromArgb(255, 165, 172, 190) : Color.FromArgb(255, 175, 175, 175);
                    outline = active ? Color.FromArgb(255, 25, 27, 38) : Color.FromArgb(255, 95, 95, 95);
                    eye = outline;
                }
                ear = active ? Color.FromArgb(255, 255, 110, 150) : Color.FromArgb(255, 205, 205, 205);
                float b = active && (frame % 2 == 1) ? -1f : 0f; // podskok w biegu

                using (var silhouettePen = new Pen(outline, 4.4f))
                using (var legPen = new Pen(outline, 3.6f))
                using (var tailPen = new Pen(outline, 2.8f))
                using (var bodyBrush = new SolidBrush(body))
                using (var earBrush = new SolidBrush(ear))
                using (var eyeBrush = new SolidBrush(eye))
                using (var head = new GraphicsPath())
                {
                    silhouettePen.LineJoin = LineJoin.Round;
                    legPen.StartCap = legPen.EndCap = LineCap.Round;
                    tailPen.StartCap = tailPen.EndCap = LineCap.Round;

                    var bodyRect = new RectangleF(3.5f, 10.5f + b, 21.5f, 15.5f);
                    var earRect = new RectangleF(12f, 2.2f + b, 11f, 11f);
                    head.AddPolygon(new[]
                    {
                        new PointF(16.5f, 10f + b),
                        new PointF(23.5f, 9f + b),
                        new PointF(29.8f, 18.5f + b),
                        new PointF(24f, 24.5f + b),
                        new PointF(16.5f, 25f + b)
                    });

                    // Ogon podwinięty do góry wzdłuż lewej krawędzi
                    float wag = active ? (frame % 2 == 0 ? 1.5f : -1.5f) : 0f;
                    g.DrawBezier(tailPen, 6f, 19f + b, 1.4f, 19f + b, 1.6f, 7f + b, 5.5f + wag, 4.8f + b);

                    // Nóżki (stopy zawsze przy dolnej krawędzi)
                    float[][] legs = active ? LegFrames[frame % FrameCount] : LegFrames[1];
                    foreach (var l in legs)
                        g.DrawLine(legPen, l[0], l[1] + b, l[2], l[3]);

                    // Wspólny kontur sylwetki: najpierw grube obrysy, potem wypełnienia na wierzchu
                    g.DrawEllipse(silhouettePen, bodyRect);
                    g.DrawPath(silhouettePen, head);
                    g.DrawEllipse(silhouettePen, earRect);
                    g.FillEllipse(bodyBrush, bodyRect);
                    g.FillPath(bodyBrush, head);
                    g.FillEllipse(bodyBrush, earRect);

                    // Wnętrze ucha, oko i nosek
                    g.FillEllipse(earBrush, 14.6f, 4.8f + b, 5.8f, 5.8f);
                    g.FillEllipse(eyeBrush, 22.6f, 13.6f + b, 3.8f, 3.8f);
                    g.FillEllipse(earBrush, 27.6f, 16.8f + b, 3.6f, 3.6f);
                }
            }
            return bmp;
        }

        // Każda noga: x1, y1 (przy tułowiu), x2, y2 (stopa)
        private static readonly float[][][] LegFrames =
        {
            new[] { new[] { 8f, 24f, 4f, 30.2f },  new[] { 19f, 24f, 23f, 30.2f } },  // rozkrok
            new[] { new[] { 8f, 24f, 8f, 30.2f },  new[] { 19f, 24f, 19f, 30.2f } },  // pod tułowiem
            new[] { new[] { 8f, 24f, 12f, 30.2f }, new[] { 19f, 24f, 15f, 30.2f } },  // skrzyżowane
            new[] { new[] { 8f, 24f, 8f, 30.2f },  new[] { 19f, 24f, 19f, 30.2f } },
        };

        public static Icon CreateIcon(int size, int frame, bool active, bool dark)
        {
            using (var bmp = Draw(size, frame, active, dark))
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
                using (var bmp = Draw(sizes[i], 0, true, false))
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
