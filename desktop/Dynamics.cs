using System;
using System.Drawing;

namespace DittoDesktop
{
    internal sealed partial class Motion
    {
        internal double Time, Phase, Beat, Walk, Run, Yaw, HeadYaw, Pitch, Spring, Turn, Flop, Curl, Clearance;
        internal bool Rebound, Resting;
        private double walkV, runV, yawV, headV, pitchV, springV, turnV, flopV, curlV;
        private double heading, envelope, oldSpeed, oldElevation, inputX, inputY;
        private long nextRest;

        static double Clamp(double v, double lo, double hi) { return v < lo ? lo : v > hi ? hi : v; }
        static double Ease(double t) { t=Clamp(t,0,1);return t*t*(3-2*t); }
        static double Angle(double a) { return Math.Atan2(Math.Sin(a),Math.Cos(a)); }

        // An exact damped oscillator. dt is measured in seconds, independent of display refresh.
        static void SpringStep(ref double v, ref double dv, double target, double dt, double f, double damping)
        {
            double d = v-target, k=f*damping, w=f*Math.Sqrt(1-damping*damping);
            double decay = Math.Exp(-k*dt), a = Math.Cos(w*dt), b = Math.Sin(w*dt)/w;
            v = target + decay*(d*a+(dv+k*d)*b);
            dv = decay*(dv*a-(f*f*d+k*dv)*b);
        }

        internal void Integrate(Point p, long now, double dpi, double dt, bool reset, int dx, int dy)
        {
            Time = now*.001;
            Phase = until == long.MaxValue ? Math.Max(0,now-actionStart)*.001 : Clamp((double)(now-actionStart)/Math.Max(1,until-actionStart),0,1);
            if (reset)
            {
                Yaw = HeadYaw = -.18; heading = 0;
                yawV=headV=walkV=runV=pitchV=springV=turnV=flopV=curlV=0;
                Walk=Run=Pitch=Spring=Turn=Flop=Curl=envelope=oldSpeed=oldElevation=inputX=inputY=0;
            }
            double follow=1-Math.Exp(-dt*19);
            inputX+=(dx/Math.Max(dt,.006)/dpi-inputX)*follow;
            inputY+=(dy/Math.Max(dt,.006)/dpi-inputY)*follow;
            double speed=Math.Sqrt(inputX*inputX+inputY*inputY);
            double distance = Math.Sqrt((x-p.X)*(x-p.X)+(y-p.Y)*(y-p.Y))/dpi;
            double activity = 1 - Ease((now-lastMove-80)/225.0);
            bool locomotion = action == Pose.Idle || action == Pose.Drag;
            if (speed>18 && (activity>0 || speed>150))
            {
                // In screen space, up means away from us. Unwrap before filtering across ±pi.
                double aim = Math.Atan2(inputX,inputY);
                heading += Angle(aim-heading) * (1-Math.Exp(-dt*40));
            }
            if (speed>50 || activity>.4) nextRest = now+700;
            Resting = now > nextRest && Math.Abs(headV)+Math.Abs(yawV)<.3 && Math.Abs(curlV)<.1;
            double speed01 = Clamp(speed/920,0,1);
            double weight = locomotion ? Ease((speed-8)/160.0) : 0;
            SpringStep(ref Walk,ref walkV,weight,dt,23,.85);
            SpringStep(ref Run,ref runV,locomotion?Ease((speed-260)/620):0,dt,18,.84);
            double rate = .88 + Math.Min(2.25,speed/490) + Run*.26;
            Beat = (Beat + dt * 2*Math.PI*rate*Clamp(Walk*1.55,0,1)) % (2*Math.PI);

            double targetWeight=locomotion?Ease((speed-14)/78)*activity:0;
            envelope += (targetWeight-envelope)*(1-Math.Exp(-dt*(targetWeight>envelope?28:11)));
            bool active = envelope>.21;
            double rest = .24*Math.Sin(Time*1.14)+.12*Math.Sin(Time*2.18);
            if (distance>5) rest += .24*Clamp((p.X-x)/(dpi*32),-1,1);
            if (action==Pose.Sleep) rest=-.28;
            if (action!=Pose.Idle) rest *= .45;
            if (envelope<.01 && speed<14) heading=Yaw;
            double requested = Yaw+Angle(rest-Yaw)*(1-envelope)+Angle(heading-Yaw)*envelope;
            double delta = Angle(requested-Yaw);
            double headDelta = Angle(requested-HeadYaw);
            if (Math.Abs(headDelta)>2.65 && headDelta*delta<0) headDelta += 2*Math.PI*Math.Sign(delta);
            SpringStep(ref HeadYaw,ref headV,HeadYaw+headDelta,dt,active?26:13,.79);
            SpringStep(ref Yaw,ref yawV,Yaw+delta,dt,active?17:10,.77);
            Yaw=Angle(Yaw);
            HeadYaw=Yaw+Clamp(Angle(HeadYaw-Yaw),-.66,.66);
            SpringStep(ref Turn,ref turnV,Clamp(yawV*.075,-1,1),dt,22,.62);

            double bounce = Math.Cos(Beat*2);
            double launch = Clamp((speed01-oldSpeed)/Math.Max(.01,dt)*.075,-1,1);
            oldSpeed = speed01;
            double stress = (Walk*.48+Run*.18)*bounce + launch*.86;
            if (action==Pose.Tap) stress += Phase<.13 ? -.9 : Phase<.42 ? 1 : Phase<.73 ? .1 : Phase<.86 ? -1 : .22;
            if (action==Pose.Hold) stress=-.8;
            SpringStep(ref Spring,ref springV,stress,dt,28,.48);
            double elevation = Walk*Math.Sin(Beat*2) + Spring*.62;
            double force = (elevation-oldElevation)/Math.Max(dt,.012);
            oldElevation=elevation;
            SpringStep(ref Flop,ref flopV,Clamp(.06*force+.38*launch,-1,1),dt,22,.4);
            SpringStep(ref Pitch,ref pitchV,.26*Run+.11*Walk+.22*launch+.08*Spring,dt,19,.55);
            SpringStep(ref Curl,ref curlV,action==Pose.Sleep ? 1 : 0,dt,action==Pose.Sleep ? 6 : 13,.74);
        }
    }
}
