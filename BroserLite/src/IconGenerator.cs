using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace BroserLite
{
    public static class IconGenerator
    {
        public static Bitmap RenderLogoBitmap(int size)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(Color.Transparent);

                float pad = size * 0.06f;
                float box = size - pad * 2f;
                float radius = size * 0.24f;

                using (GraphicsPath squircle = CreateRoundedRect(pad, pad, box, box, radius))
                {
                    using (LinearGradientBrush bg = new LinearGradientBrush(
                        new PointF(0, 0),
                        new PointF(size, size),
                        Color.FromArgb(255, 74, 152, 247),
                        Color.FromArgb(255, 26, 95, 180)))
                    {
                        g.FillPath(bg, squircle);
                    }
                    using (Pen borderPen = new Pen(Color.FromArgb(90, 255, 255, 255), Math.Max(1f, size * 0.025f)))
                    {
                        g.DrawPath(borderPen, squircle);
                    }
                }

                // Subtle globe meridian ring
                float ringPad = size * 0.20f;
                float ringSize = size - ringPad * 2f;
                using (Pen ringPen = new Pen(Color.FromArgb(85, 255, 255, 255), Math.Max(1.2f, size * 0.035f)))
                {
                    g.DrawEllipse(ringPen, ringPad, ringPad, ringSize, ringSize);
                    g.DrawEllipse(ringPen, size * 0.33f, ringPad, size * 0.34f, ringSize);
                }

                // Crisp white lightning bolt (speed & low-RAM symbol)
                PointF[] bolt = new PointF[]
                {
                    new PointF(size * 0.56f, size * 0.17f),
                    new PointF(size * 0.30f, size * 0.53f),
                    new PointF(size * 0.48f, size * 0.53f),
                    new PointF(size * 0.42f, size * 0.83f),
                    new PointF(size * 0.70f, size * 0.46f),
                    new PointF(size * 0.52f, size * 0.46f)
                };
                using (GraphicsPath boltPath = new GraphicsPath())
                {
                    boltPath.AddPolygon(bolt);
                    using (SolidBrush shadow = new SolidBrush(Color.FromArgb(60, 0, 0, 0)))
                    {
                        Matrix m = new Matrix();
                        m.Translate(0, size * 0.02f);
                        boltPath.Transform(m);
                        g.FillPath(shadow, boltPath);
                        m.Invert();
                        boltPath.Transform(m);
                    }
                    using (SolidBrush white = new SolidBrush(Color.White))
                    {
                        g.FillPath(white, boltPath);
                    }
                }
            }
            return bmp;
        }

        public static byte[] GenerateIcoBytes()
        {
            using (Bitmap bmp = RenderLogoBitmap(64))
            using (MemoryStream pngStream = new MemoryStream())
            {
                bmp.Save(pngStream, ImageFormat.Png);
                byte[] pngBytes = pngStream.ToArray();

                using (MemoryStream ico = new MemoryStream())
                using (BinaryWriter bw = new BinaryWriter(ico))
                {
                    // ICONDIR
                    bw.Write((short)0);
                    bw.Write((short)1);
                    bw.Write((short)1);

                    // ICONDIRENTRY (64x64 PNG)
                    bw.Write((byte)64);
                    bw.Write((byte)64);
                    bw.Write((byte)0);
                    bw.Write((byte)0);
                    bw.Write((short)1);
                    bw.Write((short)32);
                    bw.Write(pngBytes.Length);
                    bw.Write(22);

                    bw.Write(pngBytes);
                    bw.Flush();
                    return ico.ToArray();
                }
            }
        }

        public static Icon CreateRuntimeIcon()
        {
            byte[] bytes = GenerateIcoBytes();
            using (MemoryStream ms = new MemoryStream(bytes))
            {
                return new Icon(ms);
            }
        }

        public static void SaveIconFile(string filePath)
        {
            File.WriteAllBytes(filePath, GenerateIcoBytes());
        }

        public static GraphicsPath CreateRoundedRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath path = new GraphicsPath();
            if (r <= 0.5f)
            {
                path.AddRectangle(new RectangleF(x, y, w, h));
                return path;
            }
            float d = Math.Min(r * 2f, Math.Min(w, h));
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
