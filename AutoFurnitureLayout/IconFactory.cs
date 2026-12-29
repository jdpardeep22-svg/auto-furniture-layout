using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace FurniFlow
{
    public static class IconFactory
    {
        private static Bitmap _mainIcon;
        private static Bitmap _cadIcon;
        private static Bitmap _optIcon;
        private static Bitmap _expIcon;

        public static Bitmap CreateMainIcon()
        {
            if (_mainIcon != null) return _mainIcon;
            try
            {
                var bmp = new Bitmap(24, 24);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    InitCanvas(g, Color.FromArgb(24, 48, 78), Color.FromArgb(240, 130, 45));
                    using (var wallPen = new Pen(Color.White, 1.6f))
                    {
                        g.DrawLine(wallPen, 5, 5, 9, 5);
                        g.DrawLine(wallPen, 15, 5, 19, 5);
                        g.DrawLine(wallPen, 19, 5, 19, 19);
                        g.DrawLine(wallPen, 19, 19, 12, 19);
                        g.DrawLine(wallPen, 5, 19, 5, 5);
                        g.DrawLine(wallPen, 5, 12, 12, 12);
                    }
                    using (var winPen = new Pen(Color.FromArgb(110, 225, 255), 1.6f))
                        g.DrawLine(winPen, 9.5f, 5, 14.5f, 5);

                    using (var furnBrush = new SolidBrush(Color.FromArgb(120, 210, 245)))
                    {
                        g.FillRectangle(furnBrush, 7, 7.5f, 5.5f, 3.2f);
                        g.FillRectangle(furnBrush, 14.5f, 7.5f, 2.5f, 5.5f);
                    }
                    using (var accentPen = new Pen(Color.FromArgb(255, 155, 60), 1.4f))
                    using (var accentBrush = new SolidBrush(Color.FromArgb(255, 155, 60)))
                    {
                        g.DrawArc(accentPen, 6, 14, 6, 6, 180, 90);
                        g.FillEllipse(accentBrush, 13, 14, 3.5f, 3.5f);
                    }
                }
                _mainIcon = bmp;
                return bmp;
            }
            catch { return null; }
        }

        public static Bitmap CreateCadReaderIcon()
        {
            if (_cadIcon != null) return _cadIcon;
            try
            {
                var bmp = new Bitmap(24, 24);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    InitCanvas(g, Color.FromArgb(22, 68, 72), Color.FromArgb(80, 215, 200));
                    using (var pen = new Pen(Color.White, 1.5f))
                    {
                        g.DrawPolygon(pen, new[] { new PointF(6, 4.5f), new PointF(14.5f, 4.5f), new PointF(18.5f, 8.5f), new PointF(18.5f, 19.5f), new PointF(6, 19.5f) });
                        g.DrawLine(pen, 14.5f, 4.5f, 14.5f, 8.5f);
                        g.DrawLine(pen, 14.5f, 8.5f, 18.5f, 8.5f);
                    }
                    using (var gridPen = new Pen(Color.FromArgb(125, 240, 225), 1.2f))
                    {
                        g.DrawRectangle(gridPen, 8.5f, 11f, 7f, 6f);
                        g.DrawLine(gridPen, 12f, 11f, 12f, 17f);
                        g.DrawLine(gridPen, 8.5f, 14f, 15.5f, 14f);
                    }
                }
                _cadIcon = bmp;
                return bmp;
            }
            catch { return null; }
        }

        public static Bitmap CreateOptionsIcon()
        {
            if (_optIcon != null) return _optIcon;
            try
            {
                var bmp = new Bitmap(24, 24);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    InitCanvas(g, Color.FromArgb(52, 38, 78), Color.FromArgb(190, 140, 255));
                    using (var linePen = new Pen(Color.White, 1.6f))
                    using (var knobBrush = new SolidBrush(Color.FromArgb(255, 180, 75)))
                    {
                        g.DrawLine(linePen, 5.5f, 7.5f, 18.5f, 7.5f);
                        g.DrawLine(linePen, 5.5f, 12f, 18.5f, 12f);
                        g.DrawLine(linePen, 5.5f, 16.5f, 18.5f, 16.5f);

                        g.FillEllipse(knobBrush, 8f, 5.5f, 4f, 4f);
                        g.FillEllipse(knobBrush, 13f, 10f, 4f, 4f);
                        g.FillEllipse(knobBrush, 9.5f, 14.5f, 4f, 4f);
                    }
                }
                _optIcon = bmp;
                return bmp;
            }
            catch { return null; }
        }

        public static Bitmap CreateExporterIcon()
        {
            if (_expIcon != null) return _expIcon;
            try
            {
                var bmp = new Bitmap(24, 24);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    InitCanvas(g, Color.FromArgb(30, 62, 42), Color.FromArgb(115, 225, 145));
                    using (var pen = new Pen(Color.White, 1.6f))
                    {
                        g.DrawLine(pen, 5.5f, 15f, 5.5f, 18.5f);
                        g.DrawLine(pen, 5.5f, 18.5f, 18.5f, 18.5f);
                        g.DrawLine(pen, 18.5f, 18.5f, 18.5f, 15f);
                    }
                    using (var arrowPen = new Pen(Color.FromArgb(135, 245, 165), 1.8f))
                    {
                        g.DrawLine(arrowPen, 12f, 14.5f, 12f, 6f);
                        g.DrawLine(arrowPen, 8.5f, 9.5f, 12f, 6f);
                        g.DrawLine(arrowPen, 15.5f, 9.5f, 12f, 6f);
                    }
                }
                _expIcon = bmp;
                return bmp;
            }
            catch { return null; }
        }

        private static void InitCanvas(Graphics g, Color bg, Color border)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using (var bgBrush = new SolidBrush(bg))
            using (var borderPen = new Pen(border, 1.5f))
            {
                using (var path1 = CreateRoundedPath(1, 1, 22, 22, 4))
                    g.FillPath(bgBrush, path1);
                using (var path2 = CreateRoundedPath(1.5f, 1.5f, 21f, 21f, 4))
                    g.DrawPath(borderPen, path2);
            }
        }

        private static GraphicsPath CreateRoundedPath(float x, float y, float w, float h, float r)
        {
            float d = r * 2f;
            var path = new GraphicsPath();
            path.AddArc(x, y, d, d, 180, 90);
            path.AddArc(x + w - d, y, d, d, 270, 90);
            path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            path.AddArc(x, y + h - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
