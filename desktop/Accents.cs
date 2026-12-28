using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace DittoDesktop
{
    internal sealed partial class Rig
    {
        static void Shadow(Graphics g,double x,double scale,double elevation)
        {
            double fade=1-Clamp(elevation/22);
            float width=(float)((10+5*fade)*scale);
            using(GraphicsPath edge=new GraphicsPath())
            {
                edge.AddEllipse((float)x-width+1,10.9f,width*2,9);
                using(PathGradientBrush brush=new PathGradientBrush(edge))
                {
                    brush.CenterColor=Color.FromArgb((int)(102*fade),45,21,64);
                    brush.SurroundColors=new[]{Color.Transparent};
                    g.FillPath(brush,edge);
                }
            }
        }

        static void Star(Graphics g,double x,double y,double size,Color tone)
        {
            if(size<.3)return;
            PointF[] points=new PointF[8];
            for(int i=0;i<8;i++)
            {
                double r=i%2==0?size:size*.38;
                points[i]=new PointF((float)(x+Math.Cos(i*PI*.25)*r*.78),(float)(y+Math.Sin(i*PI*.25)*r));
            }
            using(Brush b=new SolidBrush(tone))
            using(Pen pen=new Pen(Color.FromArgb(tone.A,255,253,255),.85f))
            {
                g.DrawPolygon(pen,points);g.FillPolygon(b,points);
            }
        }
        private void Accents(Graphics g,bool effects,double bubble,double melt)
        {
            // The inset highlight has diameter 40*bubble - 2. Shorter arcs
            // can fail in GDI+ even at positive diameters.
            if(pose==Pose.Bubble&&bubble>.15)
            {
                float r=(float)(bubble*20),y=(float)(-jump+2);
                using (Pen outer=new Pen(Sticker?Color.FromArgb(200,99,163,174):Color.FromArgb(175,82,189,237),Sticker?.89f:1.35f))
                using (Pen glint=new Pen(Color.White,1.65f))
                {
                    glint.StartCap=glint.EndCap=LineCap.Round;
                    g.DrawEllipse(outer,-r,y-r,2*r,2*r);
                    g.DrawArc(glint,-r+1,y-r+1,2*r-2,2*r-2,199,38);
                    g.DrawArc(glint,-r+1,y-r+1,2*r-2,2*r-2,248,4);
                    g.DrawArc(Pens.Lavender,-r+1,y-r+1,2*r-2,2*r-2,28,52);
                }
            }
            if(pose==Pose.Sleep && Curl>.46)
            {
                for(int i=0;i<2;i++)
                {
                    double t=(p*.56+.5*i)%1; float a=(float)(2+3*t),x=(float)(9+6*t+Math.Sin(4*t)),y=(float)(-1-16*t);
                    using(Pen pen=new Pen(Color.FromArgb((int)(245*Math.Sin(t*PI)),Sticker?Color.FromArgb(37,35,34):Color.FromArgb(101,73,148)),Sticker?.91f:1.25f))
                    {
                        pen.LineJoin=LineJoin.Round;
                        pen.StartCap=pen.EndCap=LineCap.Round;
                        if(Sticker)
                        {
                            y-=1.4f;
                            g.DrawLines(pen,new[]{new PointF(x,y+.22f*a),new PointF(x+.91f*a,y),new PointF(x+.26f*a,y+a),new PointF(x+1.2f*a,y+.76f*a)});
                        }
                        else
                        g.DrawLines(pen,new[]{new PointF(x,y),new PointF(x+a,y),new PointF(x,y+a),new PointF(x+a,y+a)});
                    }
                }
            }
            if(!effects)return;
            if(pose==Pose.Tap && p>.15 && p<.86)
            {
                float x=(float)(14+4*p),y=(float)(-15-20*p);
                if(Sticker){x+=5.3f;y-=2.9f;}
                float size=(float)(4.6*Math.Sin((p-.15)/.71*PI));
                using(GraphicsPath path=new GraphicsPath())
                {
                    path.AddBezier(x,y+size,x-2*size,y-size*.33f,x-size*.41f,y-size*1.48f,x,y-size*.53f);
                    path.AddBezier(x,y-size*.53f,x+size*.41f,y-size*1.48f,x+2*size,y-size*.33f,x,y+size);
                    // GDI+ can fail to widen the heart's cusp when it shrinks
                    // below the stroke width. Keep the fill throughout the fade.
                    if (size >= Pens.White.Width) g.DrawPath(Pens.White,path);
                    g.FillPath(Sticker?Brushes.LightCoral:Brushes.HotPink,path);
                }
            }
            if(pose==Pose.Dizzy)
            {
                for(int i=0;i<3;i++)
                {
                    double a=i*PI*2/3+p*PI*5;
                    Star(g,Math.Cos(a)*16,-17+Math.Sin(a)*5,3.4,Sticker?Color.Goldenrod:Color.Orange);
                }
            }
            if(melt>.001)
            {
                using(Brush b=new SolidBrush(Color.FromArgb((int)(255*melt),255,244,253)))
                {
                    float r=(float)(melt*13);
                    g.FillEllipse(b,-r,-r,2*r,2*r);
                }
                int rays=Sticker?6:9;
                for(int i=0;i<rays;i++)
                {
                    double radius=5+24*Ease((p-.28)/.54),theta=PI*i*2/rays+p*.7;
                    Star(g,Math.Cos(theta)*radius,Math.Sin(theta)*radius,
                        (i%2+2)*(Sticker?1.18:1.46)*Pulse(p,.55,.18),Sticker?Color.FromArgb(234,172,53):i%2==0?Color.Gold:Color.Orchid);
                }
            }
            if(Sticker)
            {
                // A few tapered timing marks, drawn only on impact and during a wobble.
                double impact=pose==Pose.Tap?Pulse(p,.758,.055):0;
                double wobble=pose==Pose.Dizzy?Math.Sin(PI*p):0;
                double value=Math.Max(impact,wobble);
                if(value>.03)
                {
                    using(Pen line=new Pen(Color.FromArgb((int)(value*174),39,33,25),.72f))
                    {
                        line.StartCap=line.EndCap=LineCap.Round;
                        for(int sign=-1;sign<=1;sign+=2)
                        {
                            float x=(float)(sign*(22+2*value));
                            if(impact>0)
                            {
                                g.DrawLine(line,x,10,x+sign*4,7);
                                g.DrawLine(line,x+sign,13,x+sign*4.1f,12.6f);
                            }
                            else
                            {
                                for(int k=0;k<2;k++)
                                {
                                    float u=x+sign*k*2.6f;
                                    g.DrawBezier(line,u,-3+k,u+sign*1.2f,-1,u+sign*1.4f,3,u,5-k);
                                }
                            }
                        }
                    }
                }
            }
            else if(Run>.48&&pose!=Pose.Drag)
            {
                double t=(Beat/PI)%1;
                Star(g,-Math.Sin(yaw)*(18+6*t),12-Math.Cos(yaw)*6-4*t,2*(1-t)*Run,Color.Gold);
            }
        }
    }
}
