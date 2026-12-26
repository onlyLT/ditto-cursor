using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DittoDesktop
{
    internal struct Vec
    {
        internal double X,Y,Z;
        internal Vec(double x,double y,double z) { X=x;Y=y;Z=z; }
        public static Vec operator +(Vec a,Vec b) { return new Vec(a.X+b.X,a.Y+b.Y,a.Z+b.Z); }
        public static Vec operator -(Vec a,Vec b) { return new Vec(a.X-b.X,a.Y-b.Y,a.Z-b.Z); }
        public static Vec operator *(Vec v,double k) { return new Vec(v.X*k,v.Y*k,v.Z*k); }
    }

    // Orthographic ray/quadric intersections. Only the tiny area covered by each
    // primitive is visited. Blended depth gives soft seams and continuous normals.
    internal sealed partial class Volume : IDisposable
    {
        const float Empty = -10000;
        private float[] depth, temp;
        private int[] material, pixels;
        private int n, left, top, right, bottom;
        private double unit;
        private Bitmap output;

        internal void Begin(int side)
        {
            if (n!=side)
            {
                if (output!=null) output.Dispose();
                n=side;
                depth=new float[n*n]; temp=new float[n*n]; material=new int[n*n]; pixels=new int[n*n];
                output=new Bitmap(n,n,PixelFormat.Format32bppPArgb);
            }
            unit = n/88.0;
            for(int i=0;i<depth.Length;i++) depth[i]=Empty;
            Array.Clear(pixels,0,pixels.Length);
            left=top=n;right=bottom=0;
        }
        private void Cover(int x0,int x1,int y0,int y1)
        {
            left=Math.Min(left,x0);right=Math.Max(right,x1);
            top=Math.Min(top,y0);bottom=Math.Max(bottom,y1);
        }
        private void Sample(int i, double z, int mat, double join)
        {
            double old=depth[i];
            double h=join-Math.Abs(old-z);
            if (h>0 && mat==material[i])
                depth[i]=(float)(Math.Max(old,z)+h*h/(4*join));
            else if (z>old)
            {
                depth[i]=(float)z;
                material[i]=mat;
            }
        }

        // Axes a,b,c include the joint rotation, lean, stretch and camera orientation.
        internal void Egg(int mat,Vec p,Vec a,Vec b,Vec c,double join)
        {
            double xx=a.X*a.X+b.X*b.X+c.X*c.X, xy=a.X*a.Y+b.X*b.Y+c.X*c.Y;
            double yy=a.Y*a.Y+b.Y*b.Y+c.Y*c.Y, yz=a.Y*a.Z+b.Y*b.Z+c.Y*c.Z;
            double xz=a.X*a.Z+b.X*b.Z+c.X*c.Z, zz=a.Z*a.Z+b.Z*b.Z+c.Z*c.Z;
            double inv=1/Math.Max(.0000001,xx*yy-xy*xy);
            double qx=yy*inv, qy=xx*inv, qxy=-xy*inv;
            double dzx=qx*xz+qxy*yz, dzy=qxy*xz+qy*yz;
            double rz=Math.Sqrt(Math.Max(0,zz-dzx*xz-dzy*yz));
            double cx=n*.5+p.X*unit-.5,cy=n*.5+p.Y*unit-.5;
            int y0=Math.Max(2,(int)(cy-unit*Math.Sqrt(yy))), y1=Math.Min(n-3,(int)(cy+unit*Math.Sqrt(yy)+1));
            double du=1/unit;
            for(int y=y0;y<=y1;y++)
            {
                double dy=(y-cy)*du, mx=-dy*qxy/qx;
                double f=1-dy*dy/yy;
                if (f<=0) continue;
                double reach=Math.Sqrt(f/qx);
                int x0=Math.Max(2,(int)Math.Ceiling(cx+unit*(mx-reach))),x1=Math.Min(n-3,(int)(cx+unit*(mx+reach)));
                if (x1<x0) continue;
                Cover(x0,x1,y,y);
                double dx=(x0-cx)*du;
                double baseZ=p.Z+dzy*dy;
                for(int x=x0, i=y*n+x0;x<=x1;x++,i++,dx+=du)
                {
                    double d=dx-mx;
                    double z=baseZ+dx*dzx+rz*Math.Sqrt(Math.Max(0,f-qx*d*d));
                    Sample(i,z,mat,join);
                }
            }
        }

        // Envelope of spheres with linearly changing radius. Solve the near surface
        // analytically instead of placing a row of overlapping beads.
        internal void Tube(int mat,Vec p,double r,Vec q,double end,double join)
        {
            double u=q.X-p.X, v=q.Y-p.Y, w=q.Z-p.Z, dr=end-r;
            double k=u*u+v*v-dr*dr;
            int x0=Math.Max(2,(int)(n*.5+unit*Math.Min(p.X-r,q.X-end)-1));
            int x1=Math.Min(n-3,(int)(n*.5+unit*Math.Max(p.X+r,q.X+end)));
            int y0=Math.Max(2,(int)(n*.5+unit*Math.Min(p.Y-r,q.Y-end)-1));
            int y1=Math.Min(n-3,(int)(n*.5+unit*Math.Max(p.Y+r,q.Y+end)));
            Cover(x0,x1,y0,y1);
            double stride=1/unit;
            double tilt=k>0?w/Math.Sqrt(k+w*w):0;
            for(int y=y0;y<=y1;y++)
            {
                double dy=(y+.5-n*.5)*stride-p.Y;
                double dx=(x0+.5-n*.5)*stride-p.X;
                for(int x=x0,i=y*n+x0;x<=x1;x++,i++,dx+=stride)
                {
                    double a=r*r-dx*dx-dy*dy, b=dx*u+dy*v+r*dr;
                    double s=a+2*b-k;
                    double z=a>=0?p.Z+Math.Sqrt(a):Empty;
                    if(s>=0) z=Math.Max(z,q.Z+Math.Sqrt(s));
                    if(k>.00001)
                    {
                        double arg=a*k+b*b;
                        if(arg>=0)
                        {
                            double t=(b+tilt*Math.Sqrt(arg))/k;
                            if(t>0&&t<1) z=Math.Max(z,p.Z+t*w+Math.Sqrt(Math.Max(0,a+t*(2*b-k*t))));
                        }
                    }
                    if (z>Empty) Sample(i,z,mat,join);
                }
            }
        }

        // Ink adheres to the surface of the face. Far side features roll out of
        // view at the silhouette and front limbs are allowed to occlude them.
        internal void Mark(int mat,Vec p,Vec q,double radius,double vertical,double tolerance)
        {
            double ux=q.X-p.X, uy=(q.Y-p.Y)/vertical;
            double inv=1/Math.Max(.00001,ux*ux+uy*uy);
            int x0=Math.Max(1,(int)(n*.5+unit*(Math.Min(p.X,q.X)-radius)-1));
            int x1=Math.Min(n-2,(int)(n*.5+unit*(Math.Max(p.X,q.X)+radius)));
            int y0=Math.Max(1,(int)(n*.5+unit*(Math.Min(p.Y,q.Y)-radius*vertical)-1));
            int y1=Math.Min(n-2,(int)(n*.5+unit*(Math.Max(p.Y,q.Y)+radius*vertical)));
            for(int y=y0;y<=y1;y++)
            {
                double dy=((y+.5-n*.5)/unit-p.Y)/vertical;
                for(int x=x0,i=y*n+x0;x<=x1;x++,i++)
                {
                    if(depth[i]==Empty) continue;
                    double dx=(x+.5-n*.5)/unit-p.X;
                    double t=Math.Max(0,Math.Min(1,(dx*ux+dy*uy)*inv));
                    double a=dx-ux*t,b=dy-uy*t;
                    if(a*a+b*b<=radius*radius && depth[i]<p.Z+(q.Z-p.Z)*t+tolerance)
                        material[i]=mat|0x1000000;
                }
            }
        }

        // Surface tension smooths the interior of a continuous jelly body. Outside
        // samples are excluded, so the smallest ripples still affect the silhouette.
        internal void Settle(double strength)
        {
            int r=Math.Max(1,(int)Math.Round(strength*unit));
            for(int pass=0;pass<4;pass++)
            {
                bool vertical=(pass&1)==1;
                float[] src=vertical?temp:depth,dst=vertical?depth:temp;
                int stride=vertical?n:1;
                int first=vertical?top:left, last=vertical?bottom:right;
                int start=vertical?left:top,end=vertical?right:bottom;
                for(int k=start;k<=end;k++)
                {
                    int offset=vertical?k:k*n;
                    int count=0;
                    double sum=0;
                    for(int j=first-r;j<=last;j++)
                    {
                        if(j+r<=last)
                        {
                            float f=src[offset+(j+r)*stride];
                            if(f!=Empty){count++;sum+=f;}
                        }
                        if(j<=first-1)continue;
                        if(j-r>first)
                        {
                            float f=src[offset+(j-r-1)*stride];
                            if(f!=Empty){count--;sum-=f;}
                        }
                        int i=offset+j*stride;
                        dst[i]=src[i]==Empty || count==0 ? Empty : (float)(sum/count);
                    }
                }
            }
        }
        static int Byte(double x) { return (int)(x<0?0:x>255?255:x); }
        static double S(double v) { return v<0?0:v>1?1:v*v*(3-2*v); }
        static double Sq(double x) { return x*x; }
        private int Shade(int i, int mat, double height)
        {
            if ((mat&0x1000000)!=0) return mat | unchecked((int)0xff000000);
            double z=depth[i];
            double r=depth[i+1],l=depth[i-1],t=depth[i-n],b=depth[i+n];
            double diff=Math.Max(Math.Max(z-r,z-l),Math.Max(z-t,z-b));
            double dx=(l-r)*unit*.5, dy=(t-b)*unit*.5;
            double nz=1/Math.Sqrt(dx*dx+dy*dy+1),nx=dx*nz,ny=dy*nz;
            double ndl=(-.48*nx-.72*ny+.5*nz);
            double glint=(-.36*nx-.535*ny+.764*nz);
            // Diffuse light, lavender bounce from the ground, peach key light and a cool softbox.
            double edge=1-nz;
            double soft=S((ndl+.45)*.80);
            double low=S((ny+.08)*1.12)*.87+S((height-7)/10)*.35;
            double key=.78+.24*soft;
            double sheen=S((glint-.87)*8)*.15+S((glint-.978)*68)*.62;
            double rim=Sq(edge)*(.14+.42*S((nx-ny+.3)*.72));
            double ambient=S((Math.Max(Math.Max(l,r),Math.Max(t,b))-z-1.2)*.4);
            int cr=mat>>16,cg=mat>>8&255,cb=mat&255;
            double red=cr*key+21*soft-30*low+14*ambient;
            double green=cg*(key-.09)+27*soft-35*low;
            double blue=cb*(key+.07)+9+4*low;
            double w=Math.Min(.92,sheen+rim);
            red+=(255-red)*w;green+=(252-green)*w;blue+=(255-blue)*w;
            double seam=S((diff*unit-2.2)*.32);
            double dark=Math.Max(ambient*.26,seam*.58);
            red+=(45-red)*dark;green+=(24-green)*dark;blue+=(74-blue)*dark;
            return unchecked((int)0xff000000) | Byte(red)<<16 | Byte(green)<<8 | Byte(blue);
        }

        internal Bitmap Finish()
        {
            int edge=Math.Max(1,(int)Math.Round(unit*1.05));
            int dark=Math.Max(1,(int)Math.Round(unit*.62));
            // Edge bands are generated in the supersampled buffer, not baked into the model.
            for(int y=top;y<=bottom;y++)
            {
                for(int x=left,i=y*n+left;x<=right;x++,i++)
                {
                    if (depth[i]==Empty) continue;
                    int color=Shade(i,material[i],(y-n*.5)/unit);
                    bool outline=depth[i-1]==Empty||depth[i+1]==Empty||depth[i+n]==Empty||depth[i-n]==Empty;
                    if(outline)
                    {
                        for(int v=-edge;v<=edge;v++)
                        {
                            if(y+v<0||y+v>=n)continue;
                            int span=(int)Math.Sqrt(edge*edge-v*v);
                            for(int u=-span;u<=span;u++)
                            {
                                if(x+u<0||x+u>=n)continue;
                                int j=i+n*v+u;
                                if(depth[j]==Empty) pixels[j]=unchecked((int)0xf8f6f2f8);
                                else if(u*u+v*v<=dark*dark) pixels[j]=unchecked((int)0xff432651);
                            }
                        }
                    }
                    if(pixels[i]==0) pixels[i]=color;
                }
            }
            BitmapData data=output.LockBits(new Rectangle(0,0,n,n),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            Marshal.Copy(pixels,0,data.Scan0,pixels.Length);
            output.UnlockBits(data);
            return output;
        }
        public void Dispose(){if(output!=null) output.Dispose();}
    }
}
