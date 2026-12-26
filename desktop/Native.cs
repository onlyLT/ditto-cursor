using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DittoDesktop
{
    // A per-pixel alpha window with no focus, taskbar button or input surface.
    internal sealed class SpriteLayer : NativeWindow, IDisposable
    {
        internal const int LayerFlags = 0x80000 | 0x20 | 0x80 | 0x08000000 | 0x08;
        private const uint MoveOnly = 0x0010 | 0x0001 | 0x0004 | 0x0200;
        private IntPtr dc, dib, old;
        private Bitmap buffer;
        private Graphics graphics;
        private Point position;
        private bool shown;
        internal bool Visible { get { return shown; } }

        internal SpriteLayer()
        {
            CreateParams p = new CreateParams();
            p.Caption = "Ditto Cursor";
            p.ExStyle = LayerFlags;
            p.Style = unchecked((int)0x80000000) | 0x08000000;
            CreateHandle(p);
            dc = CreateCompatibleDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) throw new Win32Exception();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84) { m.Result = new IntPtr(-1); return; } // HTTRANSPARENT
            if (m.Msg == 0x21) { m.Result = new IntPtr(3); return; }  // MA_NOACTIVATE
            base.WndProc(ref m);
        }

        internal Graphics Begin(int side)
        {
            if (buffer == null || buffer.Width != side)
            {
                ReleaseSurface();
                BitmapHeader h = new BitmapHeader();
                h.Size = 40; h.Width = side; h.Height = -side; h.Planes = 1; h.BitCount = 32;
                IntPtr pixels;
                dib = CreateDIBSection(dc, ref h, 0, out pixels, IntPtr.Zero, 0);
                if (dib == IntPtr.Zero) throw new Win32Exception();
                old = SelectObject(dc, dib);
                buffer = new Bitmap(side, side, side * 4, PixelFormat.Format32bppPArgb, pixels);
                graphics = Graphics.FromImage(buffer);
                graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                graphics.SmoothingMode = SmoothingMode.None;
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
            }
            graphics.ResetTransform();
            graphics.Clear(Color.Transparent);
            return graphics;
        }

        internal void Present(Point center, int opacity)
        {
            graphics.Flush(FlushIntention.Sync);
            Point origin = Point.Empty;
            position = new Point(center.X - buffer.Width / 2, center.Y - buffer.Height / 2);
            Size size = buffer.Size;
            Blend blend = new Blend { Op = 0, Alpha = (byte)(opacity * 255 / 100), Format = 1 };
            if (!UpdateLayeredWindow(Handle, IntPtr.Zero, ref position, ref size, dc, ref origin, 0, ref blend, 2))
            {
                Hide();
                return;
            }
            if (!shown)
            {
                shown = SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0010 | 0x0001 | 0x0002 | 0x0040);
            }
        }

        internal void Move(Point center)
        {
            if (!shown) return;
            Point next = new Point(center.X - buffer.Width / 2, center.Y - buffer.Height / 2);
            if (next == position) return;
            position = next;
            SetWindowPos(Handle, IntPtr.Zero, next.X, next.Y, 0, 0, MoveOnly);
        }

        internal void Hide()
        {
            if (shown) ShowWindow(Handle, 0);
            shown = false;
        }

        private void ReleaseSurface()
        {
            if (graphics != null) graphics.Dispose();
            if (buffer != null) buffer.Dispose();
            if (dib != IntPtr.Zero)
            {
                SelectObject(dc, old);
                DeleteObject(dib);
            }
            graphics = null; buffer = null; dib = IntPtr.Zero;
        }

        public void Dispose()
        {
            Hide();
            ReleaseSurface();
            if (dc != IntPtr.Zero) DeleteDC(dc);
            dc = IntPtr.Zero;
            if (Handle != IntPtr.Zero) DestroyHandle();
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct Blend { internal byte Op, Flags, Alpha, Format; }

        [StructLayout(LayoutKind.Sequential)]
        struct BitmapHeader
        {
            internal uint Size;
            internal int Width, Height;
            internal ushort Planes, BitCount;
            internal uint Compression, ImageSize;
            internal int Xppm, Yppm;
            internal uint Used, Important;
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UpdateLayeredWindow(IntPtr window, IntPtr dst, ref Point loc, ref Size size,
            IntPtr source, ref Point src, uint key, ref Blend blend, uint flags);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int how);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, uint flags);
        [DllImport("gdi32.dll", SetLastError = true)] static extern IntPtr CreateCompatibleDC(IntPtr target);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll", SetLastError = true)] static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapHeader header,
            uint colorUse, out IntPtr bits, IntPtr section, uint offset);
    }

    // Raw input is read-only. Only mouse buttons and wheel direction are used.
    // No hooks, keyboard registration, input injection, capture or event storage.
    internal sealed class MouseSource : NativeWindow, IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct Device { internal ushort Page, Usage; internal uint Flags; internal IntPtr Target; }
        [StructLayout(LayoutKind.Sequential)]
        struct CursorData { internal int Size, Flags; internal IntPtr Cursor; internal Point Location; }

        [DllImport("user32.dll",SetLastError=true)]
        static extern bool RegisterRawInputDevices(ref Device device, uint count, uint size);
        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr packet, uint command, IntPtr data, ref uint size, uint header);
        [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorData info);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Point pt);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point pt, uint mode);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int kind, out uint x, out uint y);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int virtualButton);

        readonly uint headerSize = (uint)(8 + 2 * IntPtr.Size);
        readonly IntPtr input = Marshal.AllocHGlobal(96);
        bool active;
        internal Action<int, int, Point> OnButtons;
        internal Action RestoreCursor;
        internal bool Registered { get { return active; } }

        internal MouseSource()
        {
            CreateParams p = new CreateParams();
            p.Parent = new IntPtr(-3); // HWND_MESSAGE
            p.Caption = "Ditto Mouse";
            CreateHandle(p);
            Listen(true);
        }

        internal void Listen(bool enabled)
        {
            if (enabled == active) return;
            Device device = new Device { Page = 1, Usage = 2, Flags = enabled ? 0x100u : 1u,
                Target = enabled ? Handle : IntPtr.Zero };
            if (RegisterRawInputDevices(ref device, 1, (uint)Marshal.SizeOf(typeof(Device)))) active = enabled;
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x312 && m.WParam.ToInt32() == CursorMode.HotkeyId && RestoreCursor != null)
            {
                RestoreCursor();
                return;
            }
            if (m.Msg == 0xff && active && OnButtons != null)
            {
                uint size = 96;
                uint read = GetRawInputData(m.LParam, 0x10000003, input, ref size, headerSize);
                if (read <= 96 && read >= headerSize + 8 && Marshal.ReadInt32(input) == 0)
                {
                    int offset = (int)headerSize + 4;
                    int flags = (ushort)Marshal.ReadInt16(input, offset);
                    Point location;
                    if ((flags & 0xc1f) != 0 && GetCursorPos(out location))
                        OnButtons(flags, Marshal.ReadInt16(input, offset + 2), location);
                }
            }
            base.WndProc(ref m);
        }

        internal static bool Position(out Point pt, bool hiddenByUs)
        {
            CursorData data = new CursorData { Size = Marshal.SizeOf(typeof(CursorData)) };
            bool visible = GetCursorInfo(ref data) &&
                (data.Flags == 1 || (hiddenByUs && data.Flags == 0 && data.Cursor != IntPtr.Zero));
            pt = data.Location;
            return visible;
        }

        internal static bool LeftHeld()
        {
            return (GetAsyncKeyState(1) & 0x8000) != 0;
        }

        internal static int MouseButtons()
        {
            return (LeftHeld() ? 1 : 0) | ((GetAsyncKeyState(2) & 0x8000) != 0 ? 4 : 0) |
                ((GetAsyncKeyState(4) & 0x8000) != 0 ? 16 : 0);
        }

        internal static double MonitorScale(Point location)
        {
            try
            {
                uint x, y;
                if (GetDpiForMonitor(MonitorFromPoint(location, 2), 0, out x, out y) == 0)
                    return Math.Max(1, Math.Min(4, x / 96.0));
            }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
            return 1;
        }

        public void Dispose()
        {
            Listen(false);
            OnButtons = null;
            RestoreCursor = null;
            if (Handle != IntPtr.Zero) DestroyHandle();
            Marshal.FreeHGlobal(input);
        }
    }
}
