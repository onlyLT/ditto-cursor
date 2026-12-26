using System;
using System.Drawing;
using System.Windows.Forms;

namespace DittoDesktop
{
    // These values are the row offsets in export.cjs. Each group has 24 frames.
    internal enum Pose { Idle, Right, Left, Tap, Copy, Bubble, Morph, Hold, Drag, Spin, Dizzy, Sleep }

    internal sealed partial class Motion
    {
        private readonly Options options;
        private readonly Random random = new Random();
        private Point prev, press, lastTap, turnPoint;
        private double previousDx, previousDy, travel, vx, vy, x, y;
        private int turns;
        private long lastTurn, firstTurn, shakeTime = -5000, lastInput, lastTapTime = -10000, pressedAt;
        private long lastMove = -10000, actionStart, lastTick, until;
        private bool positioned;
        private int oldForm;
        private Pose action;
        private readonly int doubleTime;
        private readonly Size doubleSize;
        internal Action<string> Sound;
        internal Action FormChanged;
        internal int ScaleSize { get; private set; }
        internal int Frame { get; private set; }
        internal Pose Animation { get; private set; }
        internal bool Backward { get; private set; }
        internal Point Center { get; private set; }
        internal bool Down { get; private set; }
        internal bool AtRest { get { return (Animation == Pose.Idle || Animation == Pose.Sleep) && Resting; } }
        internal int RenderForm { get { return Animation == Pose.Morph && Phase < .46 ? oldForm : options.FormIndex; } }
        internal bool Busy { get { return Down || action != Pose.Idle; } }
        internal double DragAngle { get; private set; }
        internal double DragFactor { get; private set; }

        internal Motion(Options prefs)
        {
            options = prefs;
            doubleTime = SystemInformation.DoubleClickTime;
            doubleSize = SystemInformation.DoubleClickSize;
        }

        internal void Reset(long now)
        {
            Down = false; action = Pose.Idle; positioned = false;
            lastInput = now; lastTapTime = lastMove = -10000; turns = 0;
            previousDx = previousDy = 0; travel = 0;
        }

        private void Play(Pose next, long now, int duration)
        {
            actionStart = now;
            if (next == Pose.Tap) Rebound = action == Pose.Hold || action == Pose.Drag;
            action = next;
            until = duration == 0 ? long.MaxValue : now + duration;
            if (Sound != null && next != Pose.Idle) Sound(next.ToString().ToLowerInvariant());
        }

        internal void Choose(int index, long now)
        {
            if (index < 0)
            {
                index = random.Next(9);
                if (index >= options.FormIndex) index++;
            }
            if (index > 9) return;
            Down = false;
            oldForm = options.FormIndex;
            options.FormIndex = index;
            lastInput = now; lastTapTime = -10000;
            Play(Pose.Morph, now, 900);
            if (FormChanged != null) FormChanged();
        }

        internal void Input(int flags, int wheel, Point p, long now, double dpi)
        {
            lastInput = now;
            if ((flags & 1) != 0)
            {
                Down = true;
                press = p;
                pressedAt = now;
                action = Pose.Idle;
            }
            if ((flags & 2) != 0 && Down)
            {
                Down = false;
                if (action == Pose.Drag || action == Pose.Hold || now - pressedAt > 435 || Distance(p, press) > 7 * dpi)
                {
                    lastTapTime = -10000;
                    Play(Pose.Tap, now, 380);
                }
                else if (options.DoubleClick && now - lastTapTime < doubleTime &&
                    Math.Abs(p.X - lastTap.X) <= Math.Max(doubleSize.Width, 5 * dpi) &&
                    Math.Abs(p.Y - lastTap.Y) <= Math.Max(doubleSize.Height, 5 * dpi))
                {
                    Choose(-1, now);
                }
                else
                {
                    lastTap = p; lastTapTime = now;
                    Play(Pose.Tap, now, 630);
                }
            }
            if (Down) return;
            if ((flags & 0xc14) != 0) lastTapTime = -10000;
            if ((flags & 4) != 0) Play(Pose.Copy, now, 1250);
            if ((flags & 16) != 0) Play(Pose.Bubble, now, 1480);
            if ((flags & 0xc00) != 0 && (action != Pose.Spin || now - actionStart > 380))
            {
                Backward = wheel > 0;
                Play(Pose.Spin, now, 820);
            }
        }

        private static double Distance(Point p, Point q)
        {
            double dx = (double)p.X - q.X, dy = (double)p.Y - q.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private void Shake(Point p, long now, double dpi)
        {
            double step = Distance(p, turnPoint);
            if (step < 19 * dpi) return;
            double dx = p.X - turnPoint.X, dy = p.Y - turnPoint.Y;
            double dot = dx * previousDx + dy * previousDy;
            if (now - lastTurn > 235 || now - firstTurn > 740)
            {
                turns = 0; travel = 0; firstTurn = now;
            }
            else if (dot < -.62 * step * Math.Sqrt(previousDx * previousDx + previousDy * previousDy)) turns++;
            previousDx = dx; previousDy = dy; lastTurn = now;
            travel += step;
            turnPoint = p;
            if (turns >= 3 && travel > 250 * dpi && now - shakeTime > 1700)
            {
                shakeTime = now; turns = 0; travel = 0;
                Play(Pose.Dizzy, now, 1550);
            }
        }

        // Solve a critically damped spring analytically. A slow UI frame cannot overshoot.
        private static void Follow(ref double value, ref double velocity, double goal, double dt, double frequency)
        {
            double gap = value - goal, tmp = velocity + frequency * gap;
            double decay = Math.Exp(-frequency * dt);
            value = goal + (gap + tmp * dt) * decay;
            velocity = (velocity - tmp * frequency * dt) * decay;
        }

        private static int Limit(double v, int a, int b)
        {
            return (int)Math.Round(Math.Max(a, Math.Min(v, b)));
        }

        internal void Tick(Point p, Rectangle area, double dpi, long now)
        {
            ScaleSize = Math.Max(18, (int)Math.Round(options.Size * dpi));
            int radius = (int)Math.Ceiling(ScaleSize * .73);
            int dx = (int)Math.Round(18 * dpi + .58 * ScaleSize);
            int dy = (int)Math.Round(13 * dpi + .50 * ScaleSize);
            int mx = radius + dx, my = radius + dy;
            // Arc around the pointer instead of teleporting when crossing an edge threshold.
            double u=Ease((p.X-area.Right+mx*1.9)/(mx*1.68));
            double v=Ease((p.Y-area.Bottom+my*2.24)/(my*2.08));
            int goalX = Limit(p.X + (1-2*u)*dx-8*dpi*Math.Sin(v*Math.PI), area.Left + radius, area.Right - radius);
            int goalY = Limit(p.Y + (1-2*v)*dy+8*dpi*Math.Sin(u*Math.PI), area.Top + radius, area.Bottom - radius);

            bool reset = !positioned || now - lastTick > 350 || !area.Contains(Center);
            if (reset)
            {
                x = goalX; y = goalY; vx = vy = 0;
                turnPoint = prev = p; positioned = true;
                lastInput = now;
            }
            double dt = Math.Min(.08, Math.Max(0, now - lastTick) * .001);
            lastTick = now;
            double freq = Down ? 36 : options.Speed == 0 ? 13 : options.Speed == 1 ? 21 : 37;
            Follow(ref x, ref vx, goalX, dt, freq);
            Follow(ref y, ref vy, goalY, dt, freq);
            // Do not teleport the body when the mouse reverses or cuts across it.
            // Fade briefly if the pointer overtakes the pet, then let the spring catch up.
            double near = Math.Sqrt((x-p.X)*(x-p.X)+(y-p.Y)*(y-p.Y)) / ScaleSize;
            Clearance = .32 + .68 * Ease((near-.32)/.56);
            Center = new Point(Limit(x, area.Left + radius, area.Right - radius), Limit(y, area.Top + radius, area.Bottom - radius));
            if (now >= until) action = Pose.Idle;
            int pointerDX=p.X-prev.X, pointerDY=p.Y-prev.Y;
            if (p != prev)
            {
                lastMove = lastInput = now;
                if (action == Pose.Sleep) action = Pose.Idle;
                if (!Down && action == Pose.Idle) Shake(p, now, dpi);
                prev = p;
            }
            if (Down)
            {
                double travelNow = Distance(p, press);
                if (action != Pose.Drag && travelNow > 7 * dpi) Play(Pose.Drag, now, 0);
                else if (action == Pose.Idle && now - pressedAt >= 435) Play(Pose.Hold, now, 0);
                DragAngle = Math.Atan2(p.Y - press.Y, p.X - press.X);
                DragFactor = Math.Min(1, travelNow / (110 * dpi));
            }
            if (!Down && action == Pose.Idle && now - lastInput >= 12500) Play(Pose.Sleep, now, 0);
            Animation = action;
            if (action == Pose.Idle && (now - lastMove < 100 || Math.Abs(vx) + Math.Abs(vy) > 95 * dpi))
                Animation = vx < 0 ? Pose.Left : Pose.Right;
            Integrate(p, now, dpi, dt, reset,pointerDX,pointerDY);
            if (action == Pose.Idle)
                Frame = (int)(now * 24 / (Animation == Pose.Idle ? 2100 : 610) % 24);
            else if (until == long.MaxValue)
                Frame = (int)((now - actionStart) * 24 / (action == Pose.Sleep ? 2150 : 1050) % 24);
            else
                Frame = (int)Math.Min(23, (now - actionStart) * 24 / (until - actionStart));
        }
    }
}
