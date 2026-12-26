using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DittoDesktop
{
    // Character space uses +Y up and +Z forward. The head has its own
    // orientation and pitch. The camera looks down on the ground plane.
    internal sealed partial class Rig : IDisposable
    {
        const double PI=Math.PI;
        const int Lilac=0xd391f4;
        private readonly Volume volume = new Volume();
        internal bool Sticker=true;
        private double Time,Beat,Walk,Run,Lift,Curl,Spring,Flop,Turn;
        private double yaw, headAngle, pitch, roll, stretch, widen, squash, bob, jump, turnOver, flatten, reach;
        private double shrink, p, gaze, expression, wink, pull;
        private int id;
        private Pose pose;
        private Vec ox,oy,oz,origin,baseX,baseY,baseZ,root;
        private Vec faceX,faceY,faceZ,faceTop;
        private double separation, curve;
        private bool hasFace;
        static double Clamp(double a){ return Math.Max(0,Math.Min(1,a)); }
        static double Ease(double t){t=Clamp(t);return t*t*(3-2*t);}
        static double Pulse(double x,double t,double width)
        {
            double q=(x-t)/width; return Math.Exp(-q*q);
        }
        private Vec Rotate(double x,double y,double z)
        {
            double v=y*Math.Cos(pitch)-z*Math.Sin(pitch);
            double u=y*Math.Sin(pitch)+z*Math.Cos(pitch);
            double a=x*Math.Cos(yaw)+u*Math.Sin(yaw);
            double b=-x*Math.Sin(yaw)+u*Math.Cos(yaw);
            double h=v*Math.Cos(.20)-b*Math.Sin(.20);
            double d=v*Math.Sin(.20)+b*Math.Cos(.20);
            if(turnOver!=0)
            {
                // Rotate around an oblique axis so the crown, base and back appear in sequence.
                double cs=Math.Cos(turnOver),sn=Math.Sin(turnOver);
                double proj=(.8*a+.6*d)*(1-cs);
                double ax=a*cs-.6*h*sn+.8*proj;
                double ay=h*cs+(.6*a-.8*d)*sn;
                d=d*cs+.8*h*sn+.6*proj;
                a=ax;h=ay;
            }
            return new Vec(a*Math.Cos(roll)+h*Math.Sin(roll),-h*Math.Cos(roll)+a*Math.Sin(roll),d);
        }
        private void Body(){ox=baseX;oy=baseY;oz=baseZ;origin=root;}
        private void Head(double pivotY,double pivotZ=0)
        {
            double a=headAngle, c=Math.Cos(a),s=Math.Sin(a);
            double look=gaze-.36*pitch;
            ox=baseX*c-baseZ*s;
            Vec front=baseX*s+baseZ*c;
            oy=baseY*Math.Cos(look)+front*Math.Sin(look);
            oz=front*Math.Cos(look)-baseY*Math.Sin(look);
            origin=root+(baseY-oy)*pivotY+(baseZ-oz)*pivotZ;
        }
        private Vec Project(double x,double y,double z) {return origin+ox*x+oy*y+oz*z;}
        private void Ball(int color,double x,double y,double z,double rx,double ry,double rz,double softness=1.0)
        {
            volume.Egg(color,Project(x,y,z),ox*rx,oy*ry,oz*rz,softness*shrink);
        }
        private void Limb(int color,double x,double y,double z,double r1,double ex,double ey,double ez,double r2,double softness=.8)
        {
            double k=shrink*Math.Min(1,stretch+.12);
            volume.Tube(color,Project(x,y,z),r1*k,Project(ex,ey,ez),r2*k,softness*k);
        }
        private void Face(double x,double eyeY,double frontZ,double halfGap=5,double curveRadius=12)
        {
            faceTop=Project(x,eyeY,frontZ);faceX=ox;faceY=oy;faceZ=oz;
            separation=halfGap;curve=curveRadius;hasFace=true;
        }
        private Vec Skin(double x,double y)
        {
            double curvature=curve-Math.Sqrt(Math.Max(.01,curve*curve-x*x-y*y*.73));
            return faceTop+faceX*x+faceY*y-faceZ*curvature;
        }
        private void Stroke(int color,double x,double y,double x1,double y1,double r,double a=1)
        {
            double side=(x1+x)*.5/curve;
            double facing=faceZ.Z+faceX.Z*side+faceY.Z*(y+y1)*.5/curve;
            if(facing<-.05*shrink) return;
            double fade=Clamp(.38+2.2*facing/shrink);
            double radius=r*shrink*fade;
            volume.Mark(color,Skin(x,y),Skin(x1,y1),radius,a*(.86+.14*stretch),(id==0?5.2:2.4)*shrink);
        }
        private void Expression()
        {
            if(!hasFace) return;
            int ink=Sticker?(id==9?0xffd66b:0x221c27):0x2f183b;
            double g=separation, r=Sticker?1.08:id==0?1.03:1.06;
            double lid=Math.Max(wink,Math.Max(Curl,flatten));
            double happy=expression;
            for(int s=-1;s<=1;s+=2)
            {
                double x=s*g;
                if(pose==Pose.Dizzy && p<.83)
                {
                    for(int k=0;k<13;k++)
                    {
                        double t=k*.615,a=k*.12;
                        Stroke(ink,x+a*Math.Cos(t),a*Math.Sin(t),x+(a+.12)*Math.Cos(t+.615),(a+.12)*Math.Sin(t+.615),.43);
                    }
                }
                else if(lid>.58||happy>.53)
                {
                    double h=happy>.53?.92:-.54;
                    Stroke(ink,x-1.48,-.04,x,h,.63);
                    Stroke(ink,x,h,x+1.48,-.04,.63);
                }
                else
                {
                    Stroke(ink,x,0,x,0,r,(Sticker?1.05:1.16)-.94*lid);
                    if (lid<.25&&!Sticker) Stroke(0xfff6fe,x-.32,.4,x-.32,.4,.275);
                }
                if((id==0||id==6)&&!Sticker)
                    Stroke(0xff8bba,x+s*1.18,-1.86,x+s*3.25,-1.86,.69,.93);
            }
            if(pose==Pose.Bubble&&p<.84)
            {
                Stroke(ink,0,-3.2,0,-3.2,1.37);Stroke(0xff8fad,0,-3.2,0,-3.2,.67);return;
            }
            if(happy>.35)
            {
                for(int k=0;k<10;k++)
                {
                    double t=k/9.0, w=(1-t*t)*g*.86;
                    Stroke(ink,-w,-2.4-t*3.25,w,-2.4-t*3.25,.59);
                }
                Stroke(0xff869a,-1.62,-4.38,1.62,-4.38,.75);
            }
            else
            {
                double arc=pose==Pose.Dizzy?-1:1.26-Curl*.54;
                for(int k=-6;k<6;k++)
                {
                    double a=k/6.0,b=(k+1)/6.0;
                    double down=(Sticker?4.03:3.72)+flatten*2.1+.65*Curl;
                    Stroke(ink,g*1.09*a,-down+arc*a*a,g*1.09*b,-down+arc*b*b,Sticker?.58:.62);
                }
            }
        }

        private void Ditto()
        {
            double stride=Math.Sin(Beat), swing=Math.Cos(Beat);
            double heave=Walk*(.72+.67*Run);
            double ripple=Math.Sin(Time*3.1)*.34;
            double sink=flatten*2+Curl*2.6;
            // The belly and foot pads settle first. Their support alternates left/right.
            Ball(Lilac,0,11.1,0,14.15,10.9,11.65,6);
            Ball(Lilac,-.4,5.9,1,14.78,5.8,10.75,5);
            for(int s=-1;s<=1;s+=2)
            {
                double step=s*stride*heave;
                double up=Math.Max(0,s*swing)*heave;
                Ball(Lilac,s*(11.75+flatten*2+step*.45),4.55+up*1.8+Lift*1.55,
                    -.65+step*3.25-Lift,6.3,4.56,7.15,5.6);
                Ball(Lilac,s*7.2,4.2+up,.75-step*3.1,6.65,4.18,8.2,5.6);
            }
            Ball(Lilac,-.6,4.11+.22*ripple,7.08,7.65,4.54,5.21,4.6);
            // Head lobes ripple out of phase with the base. The contour is purposefully asymmetric.
            double crown=20.1+Flop*.48+heave*.22-sink;
            double sway=.65*Turn+.48*Walk*stride+(Sticker?.65*Math.Sin(Time*1.9):0);
            Ball(Lilac,sway*.4,14.1,0,13.55,10.85,9.8,7.5);
            Head(12);
            Ball(Lilac,sway,crown-.8,.13,12.35,8.05,9.58,6.4);
            Ball(Lilac,sway-3.36,crown+3.06+ripple,-.46,6.6,6.15,7.43,4.75);
            Ball(Lilac,sway+5.43,crown+1.8-ripple,-.4,6.15,5.81,7.45,4.22);
            Face(sway,crown+.3,10.5,5.36,14.4);
            Body();
            for(int s=-1;s<=1;s+=2)
            {
                double wave=Math.Sin(Time*2.85+s*1.46);
                double beat=heave*s*stride;
                double up=Lift*(1+.12*s)+.06*wave;
                double ex=s*(14.01+.58*wave+1.07*up-1.46*Curl);
                double ey=16.35-1.94*s+8.8*up+1.8*beat+1.4*Flop-6.6*Curl-4*flatten;
                if(Sticker)ey+=.68*wave-1.22*s+beat*.78;
                double ez=1.54+beat*3.5+2.2*up-1.7*Run;
                double width=4.55-.24*s;
                Limb(Lilac,s*8.5,14.5,0,6.45,ex,ey,ez,width,5.0);
                Ball(Lilac,ex,ey,ez,width,4.46+.36*Flop,5.26,1.8);
            }
            if (pose==Pose.Drag && reach>.1)
            {
                double length=11+22*reach, tx=-Math.Sin(pull-yaw)*length,tz=-Math.Cos(pull-yaw)*length;
                double tip=7+Spring*1.6+Math.Max(0,-Math.Cos(pull))*reach*8;
                Limb(Lilac,0,9,0,8.3,tx*.71,tip*.79,tz*.71,3.67,5.4);
                Limb(Lilac,tx*.64,tip*.79,tz*.64,4,tx,tip,tz,2.75,3.8);
                Ball(Lilac,tx,tip,tz,4.38,4.16,4.22,2);
            }
        }

        private void Shape(double scale,double dx,double dy,double rotation)
        {
            hasFace=false;shrink=scale;
            double save=yaw;
            yaw+=rotation;
            baseX=Rotate(widen*scale,0,0);
            baseY=Rotate(0,stretch*scale,0);
            baseZ=Rotate(0,0,Math.Sqrt(widen)*scale);
            // Place feet on the ground while standing and rotate through the centre during a roll.
            double anchor=14.6-dy-jump-bob-15*stretch*scale;
            root=new Vec(dx,anchor,0)-baseY*15;
            Body();
            if(id==0) Ditto();
            else if(id==1||id==5||id==6) BuildA(id);
            else if(id>=2&&id<=4) BuildB(id);
            else BuildC(id);
            Expression();
            yaw=save;
        }

        private void PoseFor(Motion m)
        {
            id=m.RenderForm;pose=m.Animation;p=m.Phase;
            Time=m.Time;Beat=m.Beat;Walk=Clamp(m.Walk);Run=Clamp(m.Run);
            Spring=m.Spring;Flop=m.Flop;Turn=m.Turn;Curl=Clamp(m.Curl);
            yaw=m.Yaw;headAngle=m.HeadYaw-m.Yaw;
            pitch=m.Pitch+.04*Curl;roll=.126*Turn+.046*Walk*Math.Sin(Beat);
            double breath=.5*Math.Sin(Time*3.23)+.5*Math.Sin(Time*2.59+.38);
            gaze=-.055+.041*breath+.035*Math.Cos(Time*1.93);
            wink=Pulse(Time%4.17,.87,.062)+Pulse(Time%7.29,4.3,.056);
            double drive=Walk*(.45+.55*Run);
            double hop=Math.Max(0,Math.Sin(Beat*2-.9));
            jump=0;bob=(id==0?3.7:2.25)*drive*hop + .28*Walk;
            squash=.08*Spring+.024*breath-(id==0?.18:.13)*Curl;
            flatten=expression=Lift=reach=turnOver=0;
            pitch+=.27*Curl;
            roll-=.17*Curl;
            squash-=.12*Curl;
            gaze+=.18*Curl;
            if (pose==Pose.Tap)
            {
                double flight=Clamp((p-.13)/.60);
                double up=4*flight*(1-flight);
                double energy=m.Rebound?.68:1;
                jump=energy*up*11.4+1.75*Pulse(p,.885,.059);
                squash+=energy*(-.22*Pulse(p,.094,.069)+.13*Pulse(p,.21,.075)-.18*Pulse(p,.753,.057)+.065*Pulse(p,.86,.057));
                Lift=Ease((p-.1)/.19)*(1-Ease((p-.57)/.24));
                expression=Lift;gaze-=Lift*.15;
                roll+=.13*Math.Sin(p*PI*2)*up;
            }
            else if(pose==Pose.Hold)
            {
                flatten=Ease(p/.18);squash-=flatten*(.45+.02*Math.Sin(p*11));pitch*=.26;
            }
            else if(pose==Pose.Drag)
            {
                reach=m.DragFactor;
                pull=PI/2-m.DragAngle;
                squash-=.13*reach;
                pitch+=.26*reach;
                gaze-=.18*reach;
            }
            else if(pose==Pose.Spin)
            {
                turnOver=Ease(p)*PI*2*(m.Backward?-1:1);
                jump=6*Math.Sin(p*PI);
                squash-=.08*Math.Sin(p*PI);
                yaw+=.48*Math.Sin(p*PI*2);
            }
            else if(pose==Pose.Dizzy)
            {
                roll+=.32*Math.Sin(p*PI*7)*(1-p*.74);
                yaw+=.65*Math.Sin(p*PI*5);
                headAngle+=.31*Math.Cos(p*PI*6);
                squash-=.21*Pulse(p,.64,.16);
            }
            else if(pose==Pose.Bubble)
            {
                Lift=.38*Math.Sin(PI*p);jump=9*Math.Sin(PI*p);
                roll+=.22*Math.Sin(PI*2*p);squash-=.07*Math.Sin(p*PI);
            }
            else if(pose==Pose.Morph)
            {
                squash-=.32*Pulse(p,.28,.1);squash+=.16*Pulse(p,.67,.08)-.14*Pulse(p,.84,.07);
                yaw+=PI*2*Ease((p-.2)/.57);
                jump=7.7*Pulse(p,.55,.19); Lift=.58*Pulse(p,.63,.25);
            }
            stretch=Math.Max(.4,1+squash);
            if(id==1||id==5||id==9) stretch=Math.Min(stretch,(55-jump-bob)/41.0);
            widen=Math.Min(1.33,1/Math.Sqrt(stretch));
        }

        internal void Draw(Graphics g,Motion m,int size,bool effects)
        {
            PoseFor(m);
            double split=pose==Pose.Copy?Ease(Math.Min(p,1-p)/.285):0;
            double melt=pose==Pose.Morph?Pulse(p,.46,.115):0;
            double bubble=pose==Pose.Bubble?Ease(Math.Min(p,1-p)/.2):0;
            double scale=1-.39*split-.76*melt-.24*bubble;
            double separationX=split*13.5;
            volume.Begin(Sticker?Math.Min(616,Math.Max(232,(int)(size*5.4))):Math.Min(528,Math.Max(176,(int)(size*4.5))));
            if (split>.01)
            {
                double separation=Math.Max(0,(split-.32)/.68);
                if(split<.44) {
                    widen+=.31*split;
                    Shape(scale,0,0,0);
                } else {
                    Shape(scale,-separationX,2.5*split*(1+Math.Sin(p*PI*5)),-.45*separation);
                    Shape(scale,separationX,2.5*split*(1-Math.Sin(p*PI*5)),.45*separation);
                }
            }
            else Shape(scale,0,0,0);
            if(id==0) volume.Settle(1.85*scale);
            Bitmap image=Sticker?volume.PaperFinish(id):volume.Finish();
            GraphicsState state=g.Save();
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            g.InterpolationMode=InterpolationMode.HighQualityBilinear;
            g.ScaleTransform(size/36f,size/36f);
            if(!Sticker)
            {
                Shadow(g,-separationX,scale,jump+bob);
                if(split>.01)Shadow(g,separationX,scale,jump+bob);
            }
            g.DrawImage(image,new Rectangle(-44,-44,88,88),0,0,image.Width,image.Height,GraphicsUnit.Pixel);
            Accents(g,effects,bubble,melt);
            g.Restore(state);
        }
        internal void Preview(Graphics g,int species, double heading, int width, double step=0, double speed=0)
        {
            Options options=new Options {FormIndex=species};
            Motion m=new Motion(options);
            m.Yaw=m.HeadYaw=heading;
            m.Beat=step; m.Walk=speed; m.Run=speed*.6;
            m.Time=2; Draw(g,m,width,true);
        }
        public void Dispose(){volume.Dispose();}
    }
}
