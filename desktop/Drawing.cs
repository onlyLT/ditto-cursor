using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Reflection;

namespace DittoDesktop
{
    internal sealed class Assets : IDisposable
    {
        readonly Dictionary<string, SoundPlayer> sounds = new Dictionary<string, SoundPlayer>();
        readonly List<Stream> keep = new List<Stream>();
        internal readonly Bitmap Previews, Toys;
        private Bitmap currentArt;
        private Stream strip;
        private int currentIndex = -1;
        internal readonly Icon TrayIcon;
        SoundPlayer current;

        private Stream Resource(string name)
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (stream == null) throw new FileNotFoundException(name);
            keep.Add(stream);
            return stream;
        }

        internal Assets()
        {
            Previews = new Bitmap(Resource("previews.png"));
            Toys = new Bitmap(Resource("toys.png"));
            TrayIcon = new Icon(Resource("ditto.ico"), System.Windows.Forms.SystemInformation.SmallIconSize);
        }

        internal Bitmap Sprites(int index)
        {
            if (index != currentIndex)
            {
                if (currentArt != null) currentArt.Dispose();
                if (strip != null) strip.Dispose();
                strip = Assembly.GetExecutingAssembly().GetManifestResourceStream("form-" + index + ".png");
                currentArt = new Bitmap(strip);
                currentIndex = index;
            }
            return currentArt;
        }

        internal void LoadSound(string key)
        {
            if (sounds.ContainsKey(key)) return;
            SoundPlayer sound = new SoundPlayer(Resource(key + ".wav"));
            sound.Load();
            sounds.Add(key, sound);
        }

        internal void Play(string key)
        {
            try
            {
                LoadSound(key);
                current = sounds[key];
                current.Play();
            }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
        }

        internal void Silence()
        {
            if (current != null) current.Stop();
            current = null;
        }

        public void Dispose()
        {
            Silence();
            foreach (SoundPlayer item in sounds.Values) item.Dispose();
            TrayIcon.Dispose();
            if (currentArt != null) currentArt.Dispose();
            if (strip != null) strip.Dispose();
            Previews.Dispose(); Toys.Dispose();
            foreach (Stream stream in keep) stream.Dispose();
        }
    }

    internal sealed class DesktopArt : IDisposable
    {
        readonly Assets resources;
        readonly Options prefs;
        readonly SpriteLayer pet = new SpriteLayer();
        readonly Rig character = new Rig();
        private int lastRest = -1;
        readonly SpriteLayer[] items = new SpriteLayer[4];
        readonly Point[] centers = new Point[4];
        readonly int[][] costumes = { new[] { 6, 8 }, new[] { 1, 5 }, new[] { 2, 3, 7 }, new[] { 4, 9 } };
        readonly int[] next = new int[4];
        readonly bool[] touching = new bool[4];
        readonly long[] recover = new long[4];
        int lastTile = -1, lastSize, lastAlpha, lastAngle, lastToySize;
        Rectangle lastArea;

        internal DesktopArt(Assets assets, Options options)
        {
            resources = assets;
            prefs = options;
        }

        internal void UpdateItems(Point cursor, Rectangle area, double dpi, Motion motion, long now)
        {
            if (!prefs.Toys) { HideItems(); return; }
            int size = Math.Max(28, (int)Math.Round(34 * dpi));
            if (area != lastArea || size != lastToySize)
            {
                HideItems();
                lastArea = area;
                lastToySize = size;
                for (int i = 0; i < items.Length; i++)
                {
                    centers[i] = new Point(i % 2 == 0 ? area.Left + size : area.Right - size,
                        area.Top + area.Height * (i < 2 ? 1 : 3) / 4);
                    touching[i] = false;
                }
            }
            for (int i = 0; i < items.Length; i++)
            {
                if (now < recover[i]) continue;
                if (items[i] == null) items[i] = new SpriteLayer();
                int dx = cursor.X - centers[i].X, dy = cursor.Y - centers[i].Y;
                bool near = dx * dx + dy * dy < size * size / 3;
                if (near && !touching[i] && !motion.Down)
                {
                    int[] ids = costumes[i];
                    int id = ids[next[i]++ % ids.Length];
                    if (id == prefs.FormIndex) id = ids[next[i]++ % ids.Length];
                    motion.Choose(id, now);
                    recover[i] = now + 2400;
                    items[i].Hide();
                }
                else if (!items[i].Visible)
                {
                    Graphics g = items[i].Begin(size);
                    if(prefs.Style==2) PaperItems.Draw(g,size,i);
                    else g.DrawImage(resources.Toys, new Rectangle(0, 0, size, size), 32 * i, 0, 32, 32, GraphicsUnit.Pixel);
                    items[i].Present(centers[i], prefs.Opacity * 9 / 10);
                }
                touching[i] = near;
            }
        }

        private static void Spark(Graphics g, int x, int y, Brush brush, int k)
        {
            g.FillRectangle(brush, x-k, y-k*2, k, k*5);
            g.FillRectangle(brush, x-k*2, y, k*3, k);
        }

        private static void Stretch(Graphics g, double factor)
        {
            // The ribbon points back to the start of the drag and is capped to stay out of the way.
            int tail = (int)(19 + 23 * factor);
            for (int n = 1; n >= 0; n--)
            {
                using (Brush fill = new SolidBrush(n == 1 ? Color.FromArgb(56,35,78) : Color.FromArgb(210,149,242)))
                {
                    for (int i = tail; i >= 8; i--)
                    {
                        double t = (double)i / tail;
                        int r = (int)Math.Round(2 + 9*(1-t)*(1-t) + 3*Math.Pow(t, 5)) + n;
                        int sag = (int)(4 * Math.Sin(t * Math.PI));
                        g.FillEllipse(fill, -i-r, sag-r, 2*r, 2*r);
                    }
                }
            }
            g.FillRectangle(Brushes.LavenderBlush, -tail-1, -2, 3, 1);
        }

        internal void Render(Motion m)
        {
            if (prefs.Sculpted)
            {
                // Continuous poses while moving; lower the redraw cadence only after settling.
                int tick=(int)(m.Time*18);
                if(m.AtRest && m.Animation==Pose.Idle && tick==lastRest && pet.Visible)
                {
                    pet.Move(m.Center);
                    return;
                }
                lastRest=tick;
                int side3D=(int)Math.Ceiling(m.ScaleSize*2.5);
                Graphics page=pet.Begin(side3D);
                page.TranslateTransform(side3D/2,side3D/2);
                character.Sticker=prefs.Style==2;
                character.Draw(page,m,m.ScaleSize,prefs.Effects);
                pet.Present(m.Center,Math.Max(1,(int)Math.Round(prefs.Opacity*m.Clearance)));
                return;
            }
            bool drag = m.Animation == Pose.Drag;
            bool spin = m.Animation == Pose.Spin;
            int row = 12 * m.RenderForm + (int)m.Animation;
            int tile = row * 24 + m.Frame;
            int angle = drag ? (int)(m.DragAngle * 16) + 128 * (int)(m.DragFactor * 12) : spin && m.Backward ? 1 : 0;
            int size = m.ScaleSize;
            int opacity=Math.Max(1,(int)Math.Round(prefs.Opacity*m.Clearance));
            if (lastTile == tile && size == lastSize && opacity == lastAlpha && angle == lastAngle && pet.Visible)
            {
                pet.Move(m.Center);
                return;
            }
            lastTile = tile; lastSize = size; lastAlpha = opacity; lastAngle = angle;
            int side = Math.Max(48, (int)Math.Ceiling(size * (drag ? 2.8 : 2.0)));
            Graphics g = pet.Begin(side);
            g.TranslateTransform(side / 2, side / 2);
            float scale = size / 36f;
            if (drag)
            {
                if (m.RenderForm == 0)
                {
                    GraphicsState s = g.Save();
                    g.RotateTransform((float)(m.DragAngle * 180 / Math.PI));
                    g.ScaleTransform(scale, scale);
                    Stretch(g, m.DragFactor);
                    g.Restore(s);
                }
                // A half turn is equivalent for the stretch axis. Keep the face upright.
                double radians = Math.Atan2(Math.Sin(m.DragAngle * 2), Math.Cos(m.DragAngle * 2)) / 2;
                g.RotateTransform((float)(radians * 38 - 6));
            }
            if (spin && m.Backward) g.ScaleTransform(-1, 1);
            int half = (int)Math.Round(32 * scale);
            g.DrawImage(resources.Sprites(m.RenderForm), new Rectangle(-half, -half, half*2, half*2),
                m.Frame * 64, (int)m.Animation * 64, 64, 64, GraphicsUnit.Pixel);
            if (prefs.Effects && (m.Animation == Pose.Left || m.Animation == Pose.Right ||
                m.Animation == Pose.Morph || m.Animation == Pose.Tap))
            {
                int dir = m.Animation == Pose.Left ? 1 : -1;
                int unit = Math.Max(1, (int)Math.Round(scale));
                for (int n = 0; n < 3; n++)
                {
                    double phase = ((m.Frame + n*8) % 24) / 24.0;
                    double theta = phase * 2.0 * Math.PI;
                    int a = (int)(scale * (m.Animation == Pose.Morph ? Math.Cos(theta)*27 : dir*(21+phase*10)));
                    int b = (int)(scale * Math.Sin(theta) * (m.Animation == Pose.Morph ? 25 : 10));
                    Spark(g, a, b, n == 0 ? Brushes.Gold : n == 1 ? Brushes.Plum : Brushes.LightSkyBlue, unit);
                }
            }
            pet.Present(m.Center, opacity);
        }

        private void HideItems()
        {
            foreach (SpriteLayer item in items) if (item != null) item.Hide();
        }

        internal void Hide()
        {
            pet.Hide(); HideItems();
        }

        public void Dispose()
        {
            character.Dispose();
            foreach (SpriteLayer item in items) if (item != null) item.Dispose();
            pet.Dispose();
        }
    }
}
