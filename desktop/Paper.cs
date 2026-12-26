using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace DittoDesktop
{
    internal sealed partial class Volume
    {
        // Keep the projected pose and the layer order, but use a small palette of
        // solid inks. Only overlapping forms cast a noticeable shadow on the paper.
        static int Pigment(int c)
        {
            switch(c)
            {
                case 0xd391f4:return 0xb18cda;
                case 0xffda42:return 0xf6c645;
                case 0xff4e52:return 0xed7356;
                case 0x452e39:return 0x312a24;
                case 0x65dec1:return 0x77c5ae;
                case 0x238985:return 0x378378;
                case 0xff984f:return 0xf39a58;
                case 0xffe696:return 0xffdfa4;
                case 0x73cceb:return 0x7cbed6;
                case 0xd68b52:return 0xc48853;
                case 0x714032:return 0x634538;
                case 0xfff0ca:return 0xf4dfaf;
                case 0xffabc9:return 0xeeaabc;
                case 0xffb9d5:return 0xf6b7c8;
                case 0x9372db:return 0x8867c0;
                case 0x438399:return 0x44666b;
                case 0xffe4a0:return 0xf4dcac;
                case 0x58618d:return 0x302f39;
                case 0xffd454:return 0xeab848;
                default: return c;
            }
        }

        private float[] paper;
        const int FloorWidth=176, FloorHeight=48;
        private readonly float[] floor=new float[FloorWidth*FloorHeight];
        private readonly float[] blur=new float[FloorWidth*FloorHeight];

        // Project the live silhouette onto a horizontal plane. Raised limbs cast a
        // lighter, more distant shadow. Paired figures retain two contact points.
        private void Ground()
        {
            Array.Clear(floor,0,floor.Length);
            int step=Math.Max(1,(int)(unit*.44));
            for(int y=top;y<=bottom;y+=step)
            {
                double h=Math.Max(0,16-(y-n*.5)/unit);
                float shade=(float)(.14+.39/(1+.2*h));
                for(int x=left,i=y*n+left;x<=right;x+=step,i+=step)
                {
                    if(depth[i]==Empty)continue;
                    int gx=(int)(FloorWidth*.5+2*((x-n*.5)/unit+.355*h));
                    int gy=(int)(25+.37*depth[i]-.184*h);
                    if(gx<1||gx>=FloorWidth-1||gy<1||gy>=FloorHeight-1)continue;
                    int a=gx+gy*FloorWidth;
                    if(floor[a]<shade)floor[a]=shade;
                    if(floor[a-1]<shade)floor[a-1]=shade;
                }
            }
            for(int pass=0;pass<4;pass++)
            {
                bool v=(pass&1)==1;
                int stride=v?FloorWidth:1, count=v?FloorHeight:FloorWidth, lines=v?FloorWidth:FloorHeight;
                int k=v?4:6;
                float[] source=v?blur:floor,dest=v?floor:blur;
                for(int s=0;s<lines;s++)
                {
                    int start=v?s:s*FloorWidth;
                    float sum=0;
                    for(int x=-k;x<count;x++)
                    {
                        if(x+k<count)sum+=source[start+(x+k)*stride];
                        if(x<0)continue;
                        if(x>k)sum-=source[start+(x-k-1)*stride];
                        dest[start+x*stride]=sum/(2*k+1);
                    }
                }
            }
            for(int y=(int)(n*.5+3*unit);y<n*.5+26*unit;y++)
            {
                double fy=((y+.5-n*.5)/unit-3)*2;
                int j=(int)fy;
                double v=fy-j;
                for(int x=0,i=y*n;x<n-1;x++,i++)
                {
                    if(pixels[i]!=0)continue;
                    double fx=(x+.5)*2/unit;
                    int ix=(int)fx;
                    int a=j*FloorWidth+ix;
                    double u=fx-ix;
                    if(ix>=FloorWidth-1)continue;
                    double d=(floor[a]*(1-u)+floor[a+1]*u)*(1-v)+
                        (floor[a+FloorWidth]*(1-u)+floor[a+FloorWidth+1]*u)*v;
                    if(d>.003) pixels[i]=(int)(d*255)<<24|(int)(d*41)<<16|(int)(d*37)<<8|(int)(d*33);
                }
            }
        }
        // Separable box filters on silhouette coverage remove the hard seams of
        // intersecting parts. Edge thickness is measured in character units.
        private void BlurMask(int r, int x0, int x1, int y0, int y1)
        {
            double inv=1.0/(2*r+1);
            for(int y=y0; y<=y1;y++)
            {
                double acc=0;
                int row=y*n;
                for(int x=x0-r;x<=x1;x++)
                {
                    if(x+r<=x1)acc+=paper[row+x+r];
                    if(x<x0)continue;
                    if(x-r-1>=x0)acc-=paper[row+x-r-1];
                    temp[row+x]=(float)(acc*inv);
                }
            }
            for(int x=x0;x<=x1;x++)
            {
                double acc=0;
                for(int y=y0-r;y<=y1;y++)
                {
                    if(y+r<=y1)acc+=temp[(y+r)*n+x];
                    if(y<y0)continue;
                    if(y-r-1>=y0)acc-=temp[(y-r-1)*n+x];
                    paper[y*n+x]=(float)(acc*inv);
                }
            }
        }

        private int Ink(int i, int species)
        {
            int mat=material[i];
            if((mat&0x1000000)!=0) return mat | unchecked((int)0xff000000);
            mat=Pigment(mat);
            int r=mat>>16, g=mat>>8&255,b=mat&255;
            double z=depth[i],l=depth[i-1],h=depth[i+1],t=depth[i-n],d=depth[i+n];
            double dx=(l-h)*unit*.5,dy=(t-d)*unit*.5;
            double inv=1/Math.Sqrt(1+dx*dx+dy*dy);
            double down=(dy+dx*.38)*inv;
            // A single broad, low-contrast wash. There are no point highlights.
            double tone=S((down-.28)*1.68);
            double crease=S((Math.Max(Math.Max(l,h),Math.Max(t,d))-z-1.65)*.42);
            double shade=(species==0?.065:.11)*tone+.24*crease;
            double baseWash=S(((i/n-n*.5)/unit-5)*.16)*(species==0?.08:.036);
            shade+=baseWash;
            return unchecked((int)0xff000000) |
                Byte(r+(42-r)*shade)<<16 | Byte(g+(24-g)*shade)<<8 | Byte(b+(58-b)*shade*.82);
        }

        internal Bitmap PaperFinish(int species)
        {
            if(paper==null || paper.Length!=depth.Length) paper=new float[n*n];
            int margin=(int)Math.Ceiling(unit*4.1);
            int x0=Math.Max(1,left-margin), x1=Math.Min(n-2,right+margin);
            int y0=Math.Max(1,top-margin), y1=Math.Min(n-2,bottom+margin);
            for(int y=y0;y<=y1;y++)
                for(int i=y*n+x0;i<=y*n+x1;i++) paper[i]=depth[i]==Empty?0:1;

            int feather=Math.Max(1,(int)Math.Round(unit*(species==0?.87:.36)));
            BlurMask(feather,x0,x1,y0,y1);
            if(species==0)BlurMask(feather,x0,x1,y0,y1);

            int extent=Math.Max(1,(int)Math.Round(unit*1.23));
            for(int y=y0;y<=y1;y++)
            for(int x=x0,i=y*n+x0;x<=x1;x++,i++)
            {
                double coverage=paper[i];
                if(coverage<.46)continue;
                int color;
                if(depth[i]!=Empty)color=Ink(i,species);
                else if(species==0)color=unchecked((int)0xffb18cda);
                else
                {
                    int neighbor=depth[i-1]!=Empty?i-1:depth[i+1]!=Empty?i+1:depth[i-n]!=Empty?i-n:i+n;
                    if(depth[neighbor]==Empty) continue;
                    color=Ink(neighbor,species);
                }
                pixels[i]=color;
                if(paper[i-1]>=.46 && paper[i+1]>=.46 && paper[i-n]>=.46 && paper[i+n]>=.46)continue;
                for(int v=-extent;v<=extent;v++)
                {
                    if(y+v<0||y+v>=n)continue;
                    int a=(int)Math.Sqrt(extent*extent-v*v);
                    int stop=Math.Min(n-1,x+a)+(y+v)*n;
                    for(int j=Math.Max(0,x-a)+(y+v)*n;j<=stop;j++)
                        if (pixels[j]==0) pixels[j]=unchecked((int)0xfffcfbf7);
                }
            }
            Ground();
            BitmapData data=output.LockBits(new Rectangle(0,0,n,n),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
            Marshal.Copy(pixels,0,data.Scan0,pixels.Length);
            output.UnlockBits(data);
            return output;
        }
    }
}
