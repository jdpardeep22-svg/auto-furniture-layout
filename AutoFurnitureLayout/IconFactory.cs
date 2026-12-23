using System.Drawing;
using System.Drawing.Drawing2D;

namespace FurniFlow
{
    public static class IconFactory
    {
        private static Bitmap _cached;

        public static Bitmap CreateFurniFlowIcon()
        {
            if (_cached != null) return _cached;

            var bmp = new Bitmap(24, 24);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Rounded blueprint tile background
                using (var bgBrush = new SolidBrush(Color.FromArgb(24, 48, 78)))
                using (var borderPen = new Pen(Color.FromArgb(240, 130, 45), 1.5f))
                {
                    FillRoundedRect(g, bgBrush, 1, 1, 22, 22, 4);
                    DrawRoundedRect(g, borderPen, 1.5f, 1.5f, 21f, 21f, 4);
                }

                // Architectural room walls (white) with door & window openings
                using (var wallPen = new Pen(Color.White, 1.6f))
                {
                    g.DrawLine(wallPen, 5, 5, 9, 5);     // Top wall left
                    g.DrawLine(wallPen, 15, 5, 19, 5);   // Top wall right
                    g.DrawLine(wallPen, 19, 5, 19, 19);  // Right wall
                    g.DrawLine(wallPen, 19, 19, 12, 19); // Bottom wall right
                    g.DrawLine(wallPen, 5, 19, 5, 5);    // Left wall
                    g.DrawLine(wallPen, 5, 12, 12, 12);  // Inner partition
                }

                // Cyan window glazing bar on top wall
                using (var winPen = new Pen(Color.FromArgb(110, 225, 255), 1.6f))
                {
                    g.DrawLine(winPen, 9.5f, 5, 14.5f, 5);
                }

                // Furniture blocks
                using (var furnBrush = new SolidBrush(Color.FromArgb(120, 210, 245)))
                {
                    g.FillRectangle(furnBrush, 7, 7.5f, 5.5f, 3.2f);
                    g.FillRectangle(furnBrush, 14.5f, 7.5f, 2.5f, 5.5f);
                }

                // Orange door swing arc & dining/flow anchor
                using (var accentPen = new Pen(Color.FromArgb(255, 155, 60), 1.4f))
                using (var accentBrush = new SolidBrush(Color.FromArgb(255, 155, 60)))
                {
                    g.DrawArc(accentPen, 6, 14, 6, 6, 180, 90);
                    g.FillEllipse(accentBrush, 13, 14, 3.5f, 3.5f);
                }
            }

            _cached = bmp;
            return bmp;
        }

        private static void FillRoundedRect(Graphics g, Brush brush, float x, float y, float w, float h, float r)
        {
            using (var path = CreateRoundedPath(x, y, w, h, r))
                g.FillPath(brush, path);
        }

        private static void DrawRoundedRect(Graphics g, Pen pen, float x, float y, float w, float h, float r)
        {
            using (var path = CreateRoundedPath(x, y, w, h, r))
                g.DrawPath(pen, path);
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
