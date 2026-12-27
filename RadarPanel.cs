using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class RadarPanel : Panel
{
    public RadarPanel() { DoubleBuffered = true; BackColor = Color.FromArgb(17, 17, 19); }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle r = ClientRectangle;
        using (Pen grid = new Pen(Color.FromArgb(45, 102, 45)))
        using (Pen glow = new Pen(Color.FromArgb(125, 242, 34, 25), 2f))
        using (Pen ring = new Pen(Color.FromArgb(185, 228, 46, 32), 1f))
        using (Pen axis = new Pen(Color.FromArgb(140, 255, 199, 54), 1f))
        using (Brush fill = new SolidBrush(Color.FromArgb(28, 143, 20, 15)))
        {
            for (int x = 6; x < r.Width; x += 18) g.DrawLine(grid, x, 12, x, r.Height - 12);
            for (int y = 12; y < r.Height; y += 18) g.DrawLine(grid, 6, y, r.Width - 6, y);
            int size = Math.Min(r.Height - 28, r.Width - 55);
            Rectangle circle = new Rectangle(25, (r.Height - size) / 2, size, size);
            g.FillEllipse(fill, circle);
            g.DrawEllipse(glow, circle);
            Rectangle inner = circle; inner.Inflate(-size / 4, -size / 4); g.DrawEllipse(ring, inner);
            Rectangle center = circle; center.Inflate(-size / 2, -size / 2); g.DrawEllipse(ring, center);
            g.DrawLine(axis, circle.Left, circle.Top + size / 2, circle.Right, circle.Top + size / 2);
            g.DrawLine(axis, circle.Left + size / 2, circle.Top, circle.Left + size / 2, circle.Bottom);
            g.FillEllipse(Brushes.Gold, circle.Left + size / 2 + 20, circle.Top + size / 2 - 15, 5, 5);
            Point[] hull = new Point[] {
                new Point(27, 65), new Point(34, 59), new Point(46, 56), new Point(183, 56),
                new Point(199, 58), new Point(215, 64), new Point(201, 69), new Point(186, 72),
                new Point(47, 72), new Point(35, 69)
            };
            using (Brush shadow = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
            using (Brush subFill = new SolidBrush(Color.FromArgb(235, 43, 54, 56)))
            using (Brush deckFill = new SolidBrush(Color.FromArgb(240, 74, 78, 68)))
            using (Pen subEdge = new Pen(Color.FromArgb(245, 255, 210, 70), 1.5f))
            using (Pen seam = new Pen(Color.FromArgb(225, 206, 176, 87), 1f))
            using (Pen detail = new Pen(Color.FromArgb(230, 255, 91, 47), 1.2f))
            {
                g.TranslateTransform(0, 3);
                g.FillPolygon(shadow, hull); g.ResetTransform();
                g.FillPolygon(subFill, hull); g.DrawPolygon(subEdge, hull);

                // Raised deck and conning tower
                Point[] deck = { new Point(49, 58), new Point(63, 53), new Point(159, 53), new Point(178, 57), new Point(183, 60), new Point(45, 60) };
                g.FillPolygon(deckFill, deck); g.DrawPolygon(seam, deck);
                Point[] sail = { new Point(93, 54), new Point(101, 45), new Point(128, 45), new Point(139, 54) };
                g.FillPolygon(subFill, sail); g.DrawPolygon(subEdge, sail);
                g.DrawLine(detail, 112, 45, 112, 37);
                g.DrawLine(seam, 118, 45, 118, 39);
                g.DrawLine(seam, 98, 51, 135, 51);
                g.DrawLine(detail, 104, 46, 104, 42);

                // Hull panels, portholes, hatches and torpedo ports
                g.DrawLine(seam, 43, 64, 202, 64);
                g.DrawLine(seam, 49, 69, 187, 69);
                for (int x = 57; x <= 177; x += 12)
                {
                    g.DrawEllipse(seam, x, 61, 3, 3);
                    g.DrawLine(seam, x + 5, 57, x + 5, 60);
                }
                g.DrawEllipse(detail, 48, 62, 4, 4); g.DrawEllipse(detail, 55, 62, 4, 4);
                g.DrawEllipse(detail, 185, 62, 4, 4); g.DrawEllipse(detail, 192, 62, 4, 4);
                g.DrawRectangle(seam, 69, 54, 14, 4);
                g.DrawLine(seam, 76, 54, 76, 58);
                g.DrawRectangle(seam, 148, 54, 13, 4);
                g.DrawLine(seam, 154, 54, 154, 58);

                // Stern planes, propeller and bow sonar detail
                g.DrawLine(subEdge, 34, 59, 31, 53); g.DrawLine(subEdge, 34, 69, 30, 75);
                g.DrawLine(detail, 28, 62, 24, 58); g.DrawLine(detail, 28, 66, 24, 70);
                g.DrawLine(subEdge, 211, 63, 217, 59); g.DrawLine(subEdge, 211, 65, 218, 69);
                g.DrawArc(detail, 208, 59, 10, 11, -70, 140);
                g.DrawLine(seam, 201, 61, 211, 64);
                g.DrawLine(seam, 45, 73, 183, 73);
            }

            using (Pen callout = new Pen(Color.FromArgb(155, 221, 173, 61), 0.8f))
            using (Pen plateEdge = new Pen(Color.FromArgb(135, 221, 173, 61), 0.7f))
            using (Brush plate = new SolidBrush(Color.FromArgb(145, 15, 18, 20)))
            using (Brush label = new SolidBrush(Color.FromArgb(205, 222, 218, 198)))
            using (Brush accent = new SolidBrush(Color.FromArgb(220, 239, 179, 62)))
            using (Brush dot = new SolidBrush(Color.FromArgb(205, 239, 179, 62)))
            using (Font small = new Font("Segoe UI", 6.5f, FontStyle.Bold))
            {
                Rectangle cmdPlate = new Rectangle(158, 13, 72, 17);
                g.FillRectangle(plate, cmdPlate); g.DrawRectangle(plateEdge, cmdPlate);
                g.FillRectangle(accent, 158, 13, 2, 17);
                g.DrawString("CMD CENTER", small, label, new PointF(164, 16));
                g.DrawLine(callout, 158, 25, 150, 31);
                g.DrawLine(callout, 150, 31, 130, 47);
                g.FillEllipse(dot, 128, 45, 3, 3);

                Rectangle nukePlate = new Rectangle(5, 97, 81, 17);
                g.FillRectangle(plate, nukePlate); g.DrawRectangle(plateEdge, nukePlate);
                g.FillRectangle(accent, 5, 97, 2, 17);
                g.DrawString("TACTICAL NUKE", small, label, new PointF(11, 100));
                g.DrawLine(callout, 86, 101, 155, 89);
                g.DrawLine(callout, 155, 89, 178, 72);
                g.FillEllipse(dot, 176, 70, 3, 3);
            }
        }
    }
}
