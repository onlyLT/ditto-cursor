using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace DittoDesktop
{
    // The optional mode is session-only. It never replaces a user's cursor files or scheme.
    internal sealed class CursorMode : IDisposable
    {
        const string Prefix = @"Local\DittoCursor.Safety.";
        [DllImport("Magnification.dll")] static extern bool MagInitialize();
        [DllImport("Magnification.dll")] static extern bool MagShowSystemCursor(bool show);
        [DllImport("Magnification.dll")] static extern bool MagUninitialize();
        [DllImport("user32.dll",SetLastError=true)] static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr window, int id);

        readonly IntPtr hwnd;
        readonly Stopwatch watch = new Stopwatch();
        EventWaitHandle ready, beat, stopped;
        SpriteLayer pin;
        Process helper;
        bool registered, initialized, armed;
        int pinSize;
        long lastBeat;
        internal bool Hidden { get; private set; }
        internal const int HotkeyId = 8201;

        internal CursorMode(IntPtr window) { hwnd = window; }

        // This small, temporary process only exists while the user opts in.
        // A crash or a stalled message pump does not leave the desktop without a pointer.
        internal static int Guard(string nonce)
        {
            Guid valid;
            if (!Guid.TryParseExact(nonce, "N", out valid)) return 2;
            string key = Prefix + nonce;
            try
            {
                using (EventWaitHandle ok = EventWaitHandle.OpenExisting(key + ".ready"))
                using (EventWaitHandle tick = EventWaitHandle.OpenExisting(key + ".beat"))
                using (EventWaitHandle done = EventWaitHandle.OpenExisting(key + ".stop"))
                {
                    if (!MagInitialize()) return 3;
                    try
                    {
                        ok.Set();
                        WaitHandle[] signals = { done, tick };
                        for (;;)
                        {
                            int result = WaitHandle.WaitAny(signals, 3000);
                            if (result == 0) return 0;
                            if (result == WaitHandle.WaitTimeout)
                            {
                                MagShowSystemCursor(true);
                                return 0;
                            }
                        }
                    }
                    finally { MagUninitialize(); }
                }
            }
            catch (WaitHandleCannotBeOpenedException) { return 4; }
            catch (UnauthorizedAccessException) { return 5; }
            catch (DllNotFoundException) { return 6; }
            catch (EntryPointNotFoundException) { return 7; }
        }

        private void Start()
        {
            // Ctrl+Alt+F8 only while opted in. Do not take over a shortcut already in use.
            registered = RegisterHotKey(hwnd, HotkeyId, 0x4003, 0x77);
            if (!registered) throw new InvalidOperationException("无法使用 Ctrl + Alt + F8，已保留系统光标。 (" + Marshal.GetLastWin32Error() + ")");
            initialized = MagInitialize();
            if (!initialized) throw new InvalidOperationException("当前桌面无法隐藏光标。");
            string nonce = Guid.NewGuid().ToString("N");
            string key = Prefix + nonce;
            ready = new EventWaitHandle(false, EventResetMode.ManualReset, key + ".ready");
            beat = new EventWaitHandle(false, EventResetMode.AutoReset, key + ".beat");
            stopped = new EventWaitHandle(false, EventResetMode.ManualReset, key + ".stop");
            helper = Process.Start(new ProcessStartInfo(Application.ExecutablePath, "--cursor-guard " + nonce)
            {
                UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden
            });
            if (helper == null) throw new InvalidOperationException("无法启动光标恢复保护。");
            watch.Restart();
            lastBeat = 0;
        }

        internal void Reveal()
        {
            if (Hidden && MagShowSystemCursor(true)) Hidden = false;
            if (pin != null) pin.Hide();
        }

        internal string Update(bool enabled, bool allow, bool showPin, Point point, double dpi)
        {
            try
            {
                if (!enabled)
                {
                    if (registered) Stop();
                    return null;
                }
                if (!registered) Start();
                long now = watch.ElapsedMilliseconds;
                if (helper.HasExited || (!armed && now > 3000))
                    throw new InvalidOperationException("光标保护已停止，已恢复系统光标。");
                if (!armed) armed = ready.WaitOne(0);
                if (now - lastBeat >= 320) { beat.Set(); lastBeat = now; }
                if (!armed || !allow)
                {
                    Reveal();
                    return null;
                }
                if (!Hidden)
                {
                    if (!MagShowSystemCursor(false)) throw new InvalidOperationException("Windows 当前无法隐藏光标。");
                    Hidden = true;
                }
                if (showPin) DrawPin(point, dpi);
                else if (pin != null) pin.Hide();
                return null;
            }
            catch (Exception e)
            {
                Stop();
                return e is InvalidOperationException ? e.Message : "无法启用光标保护，已保留系统光标。";
            }
        }

        private void DrawPin(Point position, double dpi)
        {
            if (pin == null) pin = new SpriteLayer();
            int u = Math.Max(1, (int)Math.Round(dpi * .9));
            if (pin.Visible && u == pinSize) { pin.Move(position); return; }
            pinSize = u;
            int side = u * 11;
            Graphics g = pin.Begin(side);
            for (int i=0; i<3; i++)
            {
                int r = 4 - i;
                Brush fill = i==0 ? Brushes.White : i==1 ? Brushes.Indigo : Brushes.White;
                for (int j=-r; j<=r; j++)
                {
                    int w = r - Math.Abs(j);
                    g.FillRectangle(fill, (5-w)*u, (5+j)*u, (2*w+1)*u, u);
                }
            }
            g.FillRectangle(Brushes.MediumPurple,5*u,5*u,u,u);
            pin.Present(position,100);
            if (!pin.Visible) throw new InvalidOperationException("点击位置无法显示，已恢复光标。");
        }

        internal void Stop()
        {
            Reveal();
            if (pin != null) { pin.Dispose(); pin = null; }
            if (registered) UnregisterHotKey(hwnd, HotkeyId);
            if (initialized) MagUninitialize();
            // If restoration failed, leave the recovery process armed for one final attempt.
            if (stopped != null && !Hidden) stopped.Set();
            if (helper != null) helper.Dispose();
            if (ready != null) ready.Dispose();
            if (beat != null) beat.Dispose();
            if (stopped != null) stopped.Dispose();
            helper = null;
            ready = beat = stopped = null;
            registered = initialized = armed = Hidden = false;
        }
        public void Dispose() { Stop(); }
    }
}
