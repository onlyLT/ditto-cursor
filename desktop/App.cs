using System;
using System.Windows.Forms;
using System.Drawing;
using System.Threading;
using System.IO;
using System.Diagnostics;
using System.Reflection;

[assembly: AssemblyTitle("百变怪桌面伙伴")]
[assembly: AssemblyProduct("Ditto Cursor")]
[assembly: AssemblyDescription("会变身的桌面鼠标伙伴")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace DittoDesktop
{
    internal sealed class Options
    {
        internal int Size = 36, Opacity = 100, Speed = 1, FormIndex;
        internal bool Sound, Toys, Effects = true, DoubleClick = true, Paused, HideCursor, ShowPin = true;
        internal int Style = 2;
        internal bool Sculpted { get { return Style!=0; } }
        private static string FilePath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DittoCursor", "options.txt"); }
        }
        internal void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    string[] parts = line.Split('=');
                    int v;
                    if (parts.Length != 2 || !int.TryParse(parts[1], out v)) continue;
                    switch (parts[0])
                    {
                        case "size": if (v == 26 || v == 36 || v == 48 || v == 64) Size = v; break;
                        case "opacity": if (v == 50 || v == 75 || v == 100) Opacity = v; break;
                        case "speed": if (v >= 0 && v < 3) Speed = v; break;
                        case "form": if (v >= 0 && v < 10) FormIndex = v; break;
                        case "effects": Effects = v == 1; break;
                        case "sound": Sound = v == 1; break;
                        case "toys": Toys = v == 1; break;
                        case "double": DoubleClick = v == 1; break;
                        case "pin": ShowPin = v == 1; break;
                        case "style": if (v>=0 && v<=2) Style=v; break;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        internal void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, new[] {
                    "size=" + Size, "opacity=" + Opacity, "speed=" + Speed, "form=" + FormIndex,
                    "effects=" + (Effects ? 1 : 0), "toys=" + (Toys ? 1 : 0),
                    "double=" + (DoubleClick ? 1 : 0), "sound=" + (Sound ? 1 : 0), "pin=" + (ShowPin ? 1 : 0),
                    "style=" + Style
                });
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }

    internal sealed class Companion : ApplicationContext
    {
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly Options prefs = new Options();
        readonly Assets assets;
        readonly Motion motion;
        readonly DesktopArt art;
        readonly MouseSource input;
        readonly CursorMode cursor;
        readonly NotifyIcon tray;
        readonly ContextMenuStrip menu = new ContextMenuStrip();
        readonly ToolStripMenuItem pauseEntry, soundEntry, cursorEntry;
        readonly System.Windows.Forms.Timer ticker = new System.Windows.Forms.Timer();
        readonly EventWaitHandle showRequest, quitRequest;
        PetPanel panel;
        Rectangle screen;
        double dpi = 1;
        long nextCheck, nextScreenCheck, lastPress, lastSound;
        int previousButtons;
        bool suspended, soundWasOn;
        readonly string[] names = { "百变怪", "皮卡丘", "妙蛙种子", "小火龙", "杰尼龟", "伊布", "胖丁", "耿鬼", "卡比兽", "月亮伊布" };

        internal Companion(EventWaitHandle show, EventWaitHandle quit, bool openPanel)
        {
            prefs.Load();
            showRequest = show; quitRequest = quit;
            soundWasOn = prefs.Sound;
            assets = new Assets();
            motion = new Motion(prefs);
            motion.Sound = Play; motion.FormChanged = RefreshUi;
            art = new DesktopArt(assets, prefs);
            input = new MouseSource();
            input.OnButtons = Buttons;
            cursor = new CursorMode(input.Handle);
            input.RestoreCursor = Restore;
            menu.Opening += delegate { cursor.Reveal(); };
            menu.ShowImageMargin = false;
            menu.Items.Add("形态与设置…", null, delegate { OpenPanel(); });
            menu.Items.Add("随机变身", null, delegate { Pick(-1); });
            menu.Items.Add("变回百变怪", null, delegate { Pick(0); });
            menu.Items.Add(new ToolStripSeparator());
            soundEntry = new ToolStripMenuItem("开启音效", null, delegate { prefs.Sound = !prefs.Sound; Apply(); });
            menu.Items.Add(soundEntry);
            cursorEntry = new ToolStripMenuItem("隐藏系统光标", null, delegate { prefs.HideCursor = !prefs.HideCursor; Apply(); });
            menu.Items.Add(cursorEntry);
            pauseEntry = new ToolStripMenuItem("暂停跟随", null, delegate { Pause(); });
            menu.Items.Add(pauseEntry);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("退出程序", null, delegate { ExitThread(); });
            tray = new NotifyIcon { Icon = assets.TrayIcon, ContextMenuStrip = menu, Text = "百变怪桌面伙伴" };
            tray.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left) OpenPanel();
            };
            tray.Visible = true;
            RefreshUi();
            ticker.Interval = 15;
            ticker.Tick += Tick;
            ticker.Start();
            if (openPanel) OpenPanel();
        }

        private void Play(string key)
        {
            long now = clock.ElapsedMilliseconds;
            if (!prefs.Sound || prefs.Paused || now - lastSound < 85) return;
            lastSound = now;
            assets.Play(key);
        }

        private void OpenPanel()
        {
            cursor.Reveal();
            if (panel == null || panel.IsDisposed) panel = new PetPanel(prefs, assets.Previews, Apply, Pick, Pause, ExitThread);
            panel.OpenAt(Cursor.Position);
        }

        private void RefreshUi()
        {
            tray.Text = "百变怪 · " + (prefs.Paused ? "已暂停" : names[prefs.FormIndex]) + "\n单击打开设置，右键更多操作";
            pauseEntry.Text = prefs.Paused ? "恢复跟随" : "暂停跟随";
            soundEntry.Text = prefs.Sound ? "关闭音效" : "开启音效";
            cursorEntry.Text = prefs.HideCursor ? "显示系统光标   Ctrl+Alt+F8" : "隐藏系统光标";
            if (panel != null && panel.Visible) panel.RefreshState();
        }

        private void Pick(int index)
        {
            motion.Choose(index, clock.ElapsedMilliseconds);
            prefs.Save();
        }

        private void Apply()
        {
            if (!prefs.HideCursor || prefs.Paused) cursor.Stop();
            if (!prefs.Sound) assets.Silence();
            else if (!soundWasOn) Play("ui");
            soundWasOn = prefs.Sound;
            art.Hide();
            RefreshUi();
            prefs.Save();
        }

        private void Pause()
        {
            prefs.Paused = !prefs.Paused;
            if (prefs.Paused) Restore();
            input.Listen(!prefs.Paused);
            motion.Reset(clock.ElapsedMilliseconds);
            if (prefs.Paused) { art.Hide(); assets.Silence(); }
            ticker.Interval = prefs.Paused ? 160 : 15;
            RefreshUi();
        }

        private void Restore()
        {
            prefs.HideCursor = false;
            cursor.Stop();
            RefreshUi();
        }

        private bool OverControls(Point p)
        {
            return menu.Visible || (panel != null && panel.Visible && panel.Bounds.Contains(p));
        }

        private void Buttons(int flags, int delta, Point p)
        {
            if (prefs.Paused || suspended || OverControls(p)) return;
            long now = clock.ElapsedMilliseconds;
            if ((flags & 1) != 0) lastPress = now;
            motion.Input(flags, delta, p, now, dpi);
            if (ticker.Interval > 15) ticker.Interval = 15;
        }

        private void Tick(object sender, EventArgs e)
        {
            long now = clock.ElapsedMilliseconds;
            if (now >= nextCheck)
            {
                nextCheck = now + 140;
                if (quitRequest.WaitOne(0)) { ExitThread(); return; }
                if (showRequest.WaitOne(0)) OpenPanel();
            }
            if (prefs.Paused) return;
            Point p;
            bool visible = MouseSource.Position(out p, cursor.Hidden);
            bool inSettings = menu.Visible || (panel != null && panel.Visible);
            string error = cursor.Update(prefs.HideCursor, visible && !inSettings, prefs.ShowPin, p, dpi);
            if (error != null)
            {
                Restore();
                tray.ShowBalloonTip(3200, "百变怪桌面伙伴", error, ToolTipIcon.Info);
            }
            if (!visible || OverControls(p))
            {
                if (!suspended) { art.Hide(); motion.Reset(now); suspended = true; }
                ticker.Interval = 62;
                return;
            }
            suspended = false;
            if (!screen.Contains(p) || now >= nextScreenCheck)
            {
                screen = Screen.FromPoint(p).Bounds;
                dpi = MouseSource.MonitorScale(p);
                nextScreenCheck = now + 1200;
            }
            // Poll the three mouse buttons only if raw input could not be registered.
            if (!input.Registered)
            {
                int buttons = MouseSource.MouseButtons();
                int flags = (buttons & ~previousButtons) | ((previousButtons & ~buttons) << 1);
                previousButtons = buttons;
                if (flags != 0) Buttons(flags, 0, p);
            }
            if (motion.Down && now - lastPress > 180 && !MouseSource.LeftHeld())
                motion.Input(2, 0, p, now, dpi);
            art.UpdateItems(p, screen, dpi, motion, now);
            motion.Tick(p, screen, dpi, now);
            art.Render(motion);
            int interval = motion.AtRest && !motion.Down && !cursor.Hidden ? 31 : 15;
            if (ticker.Interval != interval) ticker.Interval = interval;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ticker.Stop(); ticker.Dispose();
                cursor.Dispose();
                tray.Visible = false; tray.Dispose(); menu.Dispose();
                if (panel != null) panel.Dispose();
                input.Dispose();
                art.Dispose();
                assets.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    static class App
    {
        [STAThread]
        static int Main(string[] args)
        {
            if (args.Length == 2 && args[0] == "--cursor-guard") return CursorMode.Guard(args[1]);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string cmd = args.Length == 0 ? "" : args[0].ToLowerInvariant();
            if (cmd == "--self-test") return Checks.Run();
            bool owner;
            using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\DittoCursor.Show.87B51", out owner))
            using (EventWaitHandle quit = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\DittoCursor.Quit.87B51"))
            {
                if (cmd == "--quit") { if (!owner) quit.Set(); return 0; }
                if (!owner) { show.Set(); return 0; }
                try
                {
                    using (Companion companion = new Companion(show, quit, cmd == "--settings"))
                        Application.Run(companion);
                    return 0;
                }
                catch (Exception error)
                {
                    MessageBox.Show("无法启动百变怪桌面伙伴。\n" + error.Message, "Ditto Cursor", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
            }
        }
    }
}
