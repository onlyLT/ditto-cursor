using System.Drawing;
using System.Drawing.Drawing2D;

namespace DittoDesktop
{
    internal static class PaperItems
    {
        private static readonly Color Paper = Color.FromArgb(252, 251, 247);

        internal static void Draw(Graphics g, int size, int index)
        {
            GraphicsState save = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.ScaleTransform(size / 34f, size / 34f);
                using (GraphicsPath floor = new GraphicsPath())
                {
                    floor.AddEllipse(6, 25, 23, 7);
                    using (PathGradientBrush shadow = new PathGradientBrush(floor))
                    {
                        shadow.CenterColor = Color.FromArgb(index == 3 ? 48 : 80, 46, 40, 35);
                        shadow.SurroundColors = new[] { Color.FromArgb(0, 46, 40, 35) };
                        g.FillPath(shadow, floor);
                    }
                }
                g.TranslateTransform(17, 16);
                switch (index)
                {
                    case 0: Berry(g); break;
                    case 1: Star(g); break;
                    case 2: Mushroom(g); break;
                    case 3: Butterfly(g); break;
                }
            }
            finally { g.Restore(save); }
        }

        private static void Cut(Graphics g, params GraphicsPath[] layers)
        {
            using (Pen edge = new Pen(Paper, 2.8f))
            {
                edge.LineJoin = LineJoin.Round;
                edge.StartCap = edge.EndCap = LineCap.Round;
                foreach (GraphicsPath p in layers) g.DrawPath(edge, p);
            }
        }

        private static SolidBrush Ink(int rgb)
        {
            return new SolidBrush(Color.FromArgb(255, rgb >> 16, rgb >> 8 & 255, rgb & 255));
        }

        private static void Berry(Graphics g)
        {
            g.RotateTransform(13);
            using (GraphicsPath fruit = new GraphicsPath())
            using (GraphicsPath crown = new GraphicsPath())
            {
                fruit.AddBezier(-.7f, 12, -6, 11, -12, 1, -9, -4);
                fruit.AddBezier(-9, -4, -6, -9, 6, -9, 9, -4);
                fruit.AddBezier(9, -4, 12, 1, 5, 12, -.7f, 12);
                fruit.CloseFigure();
                crown.AddBezier(-1, -7, -3, -10, -6, -10, -8, -10);
                crown.AddBezier(-8, -10, -8, -7, -5, -6, -4, -6);
                crown.AddBezier(-4, -6, -7, -5, -8, -4, -8, -3);
                crown.AddBezier(-8, -3, -5, -2, -2, -4, -1, -5);
                crown.AddBezier(-1, -5, -1, -2, 2, -1, 3, -1);
                crown.AddBezier(3, -1, 4, -3, 3, -5, 3, -5);
                crown.AddBezier(3, -5, 5, -3, 8, -3, 9, -4);
                crown.AddBezier(9, -4, 7, -7, 5, -8, 3, -8);
                crown.AddBezier(3, -8, 5, -9, 6, -11, 6, -12);
                crown.AddBezier(6, -12, 3, -12, 0, -10, -1, -7);
                crown.CloseFigure();
                Cut(g, fruit, crown);
                using (Brush b = Ink(0xe96153)) g.FillPath(b, fruit);
                using (Brush b = Ink(0x568452)) g.FillPath(b, crown);
                using (Brush seeds = Ink(0xffda99))
                {
                    for (int i = -1; i <= 1; ++i)
                        g.FillEllipse(seeds, i * 5 - .65f, -.35f, 1.4f, 2);
                    g.FillEllipse(seeds, -3.1f, 3.25f, 1.4f, 2);
                    g.FillEllipse(seeds, 1.85f, 3.25f, 1.4f, 2);
                    g.FillEllipse(seeds, -.85f, 7, 1.4f, 1.9f);
                }
            }
        }

        private static void Star(Graphics g)
        {
            g.RotateTransform(9);
            using (GraphicsPath shape = new GraphicsPath())
            {
                shape.AddBezier(-2, -10, 0, -14, 1, -13, 3, -8);
                shape.AddLine(3, -8, 4.4f, -4.7f);
                shape.AddBezier(4.4f, -4.7f, 15, -4, 15, -3, 9, 2);
                shape.AddLine(9, 2, 7, 3.7f);
                shape.AddBezier(7, 3.7f, 10, 13, 9, 13, 1, 8.8f);
                shape.AddLine(1, 8.8f, 0, 8.1f);
                shape.AddBezier(0, 8.1f, -10, 14, -10, 13, -7, 3.1f);
                shape.AddBezier(-7, 3.1f, -16, -4, -14, -5, -4.3f, -5.2f);
                shape.CloseFigure();
                Cut(g, shape);
                using (Brush b = Ink(0xf2bb38)) g.FillPath(b, shape);
                using (Pen stroke = new Pen(Color.FromArgb(255, 228, 138), 1.25f))
                {
                    stroke.StartCap = stroke.EndCap = LineCap.Round;
                    g.DrawLine(stroke, -.2f, -9.3f, -2.6f, -4.1f);
                }
            }
        }

        private static void Mushroom(Graphics g)
        {
            g.RotateTransform(-8);
            using (GraphicsPath stem = new GraphicsPath())
            using (GraphicsPath cap = new GraphicsPath())
            {
                stem.AddBezier(-4, -1, -4, 5, -10, 12, 0, 12);
                stem.AddBezier(0, 12, 10, 12, 4, 5, 4, -1);
                stem.CloseFigure();
                cap.AddBezier(-12, 0, -11, -7, -6, -11, 0, -11);
                cap.AddBezier(0, -11, 6, -11, 11, -6, 12, 0);
                cap.AddBezier(12, 0, 13, 5, 6, 3, 0, 3);
                cap.AddBezier(0, 3, -6, 3, -13, 5, -12, 0);
                cap.CloseFigure();
                Cut(g, stem, cap);
                using (Brush b = Ink(0xe4be86)) g.FillPath(b, stem);
                using (Brush b = Ink(0xd7543e)) g.FillPath(b, cap);
                using (Brush dots = Ink(0xffedce))
                {
                    g.FillEllipse(dots, -3.4f, -9.7f, 6, 5.1f);
                    g.FillEllipse(dots, -9, -3.3f, 4, 4.6f);
                    g.FillEllipse(dots, 4, -4.2f, 4.5f, 4.9f);
                }
            }
        }

        private static void Butterfly(Graphics g)
        {
            g.RotateTransform(11);
            using (GraphicsPath wings = new GraphicsPath())
            using (GraphicsPath feelers = new GraphicsPath())
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    wings.StartFigure();
                    wings.AddBezier(0, -2, s*3, -8, s*12, -14, s*12, -7);
                    wings.AddBezier(s*12, -7, s*12, -2, s*10, 0, s*6, 1);
                    wings.AddBezier(s*6, 1, s*11, 2, s*9, 10, s*5, 10);
                    wings.AddBezier(s*5, 10, s*2, 10, s*1, 7, 0, 4);
                    wings.CloseFigure();
                    feelers.StartFigure();
                    feelers.AddBezier(0, -2, 0, -6, s, -8, s*3, -9);
                }
                Cut(g, wings);
                using (Pen edge = new Pen(Paper, 3.8f))
                {
                    edge.StartCap = edge.EndCap = LineCap.Round;
                    g.DrawPath(edge, feelers);
                }
                using (Brush b = Ink(0x478eae)) g.FillPath(b, wings);
                using (Brush b = Ink(0x90d9d8))
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        g.FillEllipse(b, s*7-2.3f, -6.8f, 4.6f, 5.6f);
                        g.FillEllipse(b, s*5-1.6f, 2.6f, 3.2f, 3.8f);
                    }
                }
                using (Pen p = new Pen(Color.FromArgb(53, 54, 65), 1.3f))
                {
                    p.EndCap = LineCap.Round;
                    g.DrawPath(p, feelers);
                    using (Brush body = Ink(0x353641)) g.FillEllipse(body, -1.48f, -4.4f, 2.96f, 11);
                }
            }
        }
    }
}
