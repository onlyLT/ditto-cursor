using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DittoDesktop
{
    static class Checks
    {
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point pt);

        static void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException(name);
#if TEST
            Console.WriteLine("OK   " + name);
#endif
        }

#if TEST
        // GDI+ can report OutOfMemoryException while widening a tiny heart
        // or bubble highlight. Drive the real timer, including the last frames.
        static void CheckSmallAccents()
        {
            var point = new Point(500,400);
            var screen = new Rectangle(0,0,1280,800);
            using (var rig = new Rig())
            using (var frame = new Bitmap(240,240,PixelFormat.Format32bppPArgb))
            using (var g = Graphics.FromImage(frame))
            {
                g.TranslateTransform(120,120);
                foreach (bool sticker in new[]{false,true})
                foreach (int size in new[]{26,36,48,64,96})
                {
                    rig.Sticker = sticker;
                    var motion = new Motion(new Options());
                    double dpi = size/36.0;
                    motion.Tick(point,screen,dpi,0);
                    motion.Input(1,0,point,10,dpi);
                    motion.Input(2,0,point,30,dpi);
                    foreach (int ms in new[]{94,95,96,100,300,539,540,541,542})
                    {
                        motion.Tick(point,screen,dpi,30+ms);
                        if (motion.Animation!=Pose.Tap) throw new InvalidOperationException("expected tap");
                        g.Clear(Color.Transparent);
                        rig.Draw(g,motion,motion.ScaleSize,true);
                    }
                    motion.Input(16,0,point,700,dpi);
                    foreach (int ms in new[]{28,40,41,45,46,60,70,73,75,740,1405,1407,1420,1434,1439,1452})
                    {
                        motion.Tick(point,screen,dpi,700+ms);
                        if (motion.Animation!=Pose.Bubble) throw new InvalidOperationException("expected bubble");
                        g.Clear(Color.Transparent);
                        rig.Draw(g,motion,motion.ScaleSize,true);
                    }
                }
            }
            Check(true, "small click hearts and bubble arcs at both ends of the animation");
        }
#endif

        internal static int Run()
        {
            try
            {
                Options prefs = new Options();
                Check(prefs.Style==2 && prefs.Sculpted,"matte sticker mode by default");
#if TEST
                Studio.Proof();
                CheckSmallAccents();
#endif
                Motion m = new Motion(prefs);
                Rectangle screen = new Rectangle(0, 0, 1280, 720);
                Point pt = new Point(600, 390);
                m.Tick(pt, screen, 1, 500);
                Check(m.Animation == Pose.Idle && m.Center.X - pt.X >= 35, "offset from cursor");
                m.Input(1, 0, pt, 1000, 1); m.Input(2, 0, pt, 1030, 1);
                m.Tick(pt, screen, 1, 1040); Check(m.Animation == Pose.Tap, "left click");
                m.Input(1, 0, pt, 1150, 1); m.Input(2, 0, pt, 1170, 1);
                m.Tick(pt, screen, 1, 1200); Check(m.Animation == Pose.Morph && m.RenderForm == 0, "double click starts as Ditto");
                m.Tick(pt, screen, 1, 1650); Check(m.Animation == Pose.Morph && m.RenderForm > 0, "morph changes form");
                m.Input(4, 0, pt, 2300, 1); m.Tick(pt, screen, 1, 2310);
                Check(m.Animation == Pose.Copy, "right click");
                m.Input(16, 0, pt, 2400, 1); m.Tick(pt, screen, 1, 2420);
                Check(m.Animation == Pose.Bubble, "wheel button");
                m.Input(1, 0, pt, 2500, 1); m.Tick(pt, screen, 1, 3000);
                Check(m.Animation == Pose.Hold, "hold");
                Point end = new Point(700, 380);
                m.Tick(end, screen, 1, 3100); Check(m.Animation == Pose.Drag, "hold to drag");
                m.Input(2, 0, end, 3140, 1); m.Tick(end, screen, 1, 3150);
                Check(!m.Down && m.Animation == Pose.Tap, "elastic release");
                m.Input(0x400, 120, pt, 4000, 1); m.Tick(pt, screen, 1, 4100);
                Check(m.Backward && m.Animation == Pose.Spin, "scroll up");
                m.Input(0x400, -120, pt, 4500, 1); m.Tick(pt, screen, 1, 4570);
                Check(!m.Backward && m.Animation == Pose.Spin, "scroll down");
                m.Tick(pt, screen, 1, 5700);
                for(int n=0; n<6; n++) m.Tick(n%2==0?end:pt, screen, 1, 5750 + n*50);
                Check(m.Animation == Pose.Dizzy, "shake");
                for(int n=1;n<=130;n++) m.Tick(pt,screen,1,6000 + n*100);
                Check(m.Animation == Pose.Sleep, "sleep");
                m.Tick(end, screen, 1, 19020);
                Check(m.Animation == Pose.Right, "wake and move");
                prefs.DoubleClick = false;
                m.Input(1,0,pt,20000,1);m.Input(2,0,pt,20050,1);
                m.Input(1,0,pt,20100,1);m.Input(2,0,pt,20150,1);
                m.Tick(pt,screen,1,20200); Check(m.Animation==Pose.Tap, "double click disabled");
                Rectangle left = new Rectangle(-1920, -230, 1920, 1080);
                m.Tick(new Point(-2, -226), left, 1.5, 20300);
                Check(left.Contains(m.Center) && m.Center.X < -36 && m.Center.Y > -190 && m.ScaleSize == 54,
                    "negative monitor coordinates, edge flip and DPI");
                Motion glide=new Motion(new Options());
                long ms=0;
                for(int i=0;i<40;i++) glide.Tick(new Point(800,600-i*9),screen,1,ms+=16);
                Check(Math.Cos(glide.Yaw)<-.88 && glide.Run>.28,"upward travel presents the back");
                bool led=false;
                for(int i=0;i<36;i++)
                {
                    glide.Tick(new Point(800+i*6,249),screen,1,ms+=16);
                    if (Math.Abs(glide.Yaw-glide.HeadYaw)>.14) led=true;
                }
                Check(led && Math.Sin(glide.Yaw)>.94,"head leads body through quarter turn");
                for(int i=0;i<60;i++)glide.Tick(new Point(1010,249),screen,1,ms+=16);
                Check(Math.Cos(glide.Yaw)>.74 && glide.Walk<.02,"settle to rest");
                Point last=glide.Center;
                double largestStep=0;
                for(int i=1011;i<1280;i++)
                {
                    glide.Tick(new Point(i,249),screen,1,ms+=16);
                    largestStep=Math.Max(largestStep,Math.Abs(last.X-glide.Center.X));
                    last=glide.Center;
                }
                Check(glide.Run<.02 && largestStep<5 && last.X<1250,"smooth screen edge avoidance");

                using (Assets assets = new Assets())
                {
                    Check(assets.Previews.Size == new Size(64,640) && assets.Toys.Size == new Size(128,32), "atlas sizes");
                    for(int i=0; i<10; i++) Check(assets.Sprites(i).Size == new Size(1536,768), "animation strip " + i);
                    foreach (string k in "tap copy bubble morph hold drag spin dizzy sleep ui".Split(' ')) assets.LoadSound(k);
                    Check(assets.TrayIcon.Width >= 16, "audio resources and tray icon");
                    prefs.FormIndex = 0;
                    prefs.DoubleClick = true;
                    using (PetPanel panel = new PetPanel(prefs, assets.Previews, delegate {}, delegate(int i) {}, delegate {}, delegate {}))
                    {
                        panel.RefreshState();
                        Check(panel.Controls.Count >= 27, "settings and form buttons");
#if TEST
                        using (Bitmap b = new Bitmap(panel.Width,panel.Height))
                        {
                            panel.DrawToBitmap(b, panel.ClientRectangle);
                            foreach (Control control in panel.Controls) control.DrawToBitmap(b, control.Bounds);
                            b.Save(@"obj\panel.png",ImageFormat.Png);
                        }
#endif
                    }
                    using (MouseSource source = new MouseSource())
                    using (SpriteLayer surface = new SpriteLayer())
                    {
                        Check(source.Registered, "mouse input registration");
                        source.Listen(false);
                        Check(!source.Registered, "pause releases input");
#if TEST
                        if (Environment.GetEnvironmentVariable("DITTO_TEST_CURSOR") == "1")
                        {
                            using (CursorMode visibility = new CursorMode(source.Handle))
                            {
                                Point pointer;
                                Check(MouseSource.Position(out pointer, false), "cursor is visible before test");
                                string failure = visibility.Update(true,false,true,pointer,1);
                                Check(failure == null, failure ?? "recovery hotkey available");
                                bool positionOk = false, hidden = false;
                                try
                                {
                                    for (int i=0;i<120;i++)
                                    {
                                        System.Threading.Thread.Sleep(20);
                                        failure = visibility.Update(true,true,true,pointer,1);
                                        if (failure != null || visibility.Hidden) break;
                                    }
                                    hidden = visibility.Hidden;
                                    positionOk = MouseSource.Position(out pointer,visibility.Hidden);
                                }
                                finally { visibility.Reveal(); }
                                Check(hidden && failure == null, failure ?? "hide with live recovery helper");
                                Check(positionOk, "pointer position available during hide");
                                Check(!visibility.Hidden && MouseSource.Position(out pointer,false), "restore on settings or pause");
                            }
                        }
#endif
                        int flags = GetWindowLong(surface.Handle,-20);
                        Check((flags & SpriteLayer.LayerFlags) == SpriteLayer.LayerFlags, "click-through, topmost, non-activating flags");
                        Point center = new Point(Screen.PrimaryScreen.Bounds.Left + 42, Screen.PrimaryScreen.Bounds.Top + 42);
                        IntPtr before = GetForegroundWindow();
                        Graphics g = surface.Begin(64);
                        g.DrawImage(assets.Sprites(0), new Rectangle(0,0,64,64),0,0,64,64,GraphicsUnit.Pixel);
                        surface.Present(center,100);
                        bool shown = surface.Visible;
                        bool hit = WindowFromPoint(center) == surface.Handle;
                        bool focused = GetForegroundWindow() != before;
                        surface.Hide();
                        Check(shown && !hit && !focused, "real layered window hit testing and focus preservation");
                    }
                    using (DesktopArt art = new DesktopArt(assets, prefs))
                    {
                        prefs.Toys = true;
                        Rectangle area = Screen.PrimaryScreen.Bounds;
                        Point center = new Point(area.Left+80,area.Top+90);
                        m.Reset(21000);
                        for (int i=0; i<10; i++)
                        {
                            long time = 21000 + i*1400;
                            m.Choose(i,time);
                            m.Tick(center,area,1,time+580);
                            art.Render(m);
                        }
                        art.UpdateItems(new Point(area.Left + 34,area.Top + area.Height/4),area,1,m,37000);
                        art.Hide();
                        Check(prefs.FormIndex == 6, "four desktop props and contact transformation");
                        prefs.Style=1;
                        m.Tick(center,area,1,37070); art.Render(m); art.Hide();
                        Check(prefs.Sculpted, "glossy style");
                        prefs.Style=0;
                        m.Tick(center,area,1,37100); art.Render(m); art.Hide();
                        Check(!prefs.Sculpted,"legacy pixel style");
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return 1;
            }
        }
    }
}
