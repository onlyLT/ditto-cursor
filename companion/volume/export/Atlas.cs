using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace DittoDesktop {
    internal sealed partial class Motion {
        // Same 8x8 sequence as mini/assets, using the original desktop volume renderer.
        internal static Motion Sprite(int id,int row,int col) {
            var m=new Motion(new Options{FormIndex=id});
            double t=col/7.0,a=col*Math.PI/4;
            m.Time=2+t*.8; m.Phase=t; m.Yaw=m.HeadYaw=-.14;
            m.oldForm=id;
            if(row==0){m.Yaw=m.HeadYaw=a; m.Time=2;}
            if(row==1){m.Animation=Pose.Tap;m.Phase=new double[]{.06,.16,.29,.4,.55,.71,.777,.92}[col];}
            if(row==2){m.Animation=Pose.Copy;m.Phase=new double[]{.05,.18,.29,.43,.58,.72,.82,.97}[col];}
            if(row==3){m.Animation=Pose.Bubble;m.Phase=new double[]{.10,.2,.32,.44,.56,.68,.8,.96}[col];}
            if(row==4){m.Animation=Pose.Spin;m.Phase=new double[]{.05,.2,.31,.42,.55,.67,.8,.96}[col];}
            if(row==5){m.Animation=Pose.Dizzy;m.Phase=(col+.5)/8.0;}
            if(row==6) {
                if(col==0){m.Yaw=m.HeadYaw=0;m.Time=2;}
                if(col==1){m.Animation=Pose.Hold;m.Phase=.31;}
                if(col==2){m.Animation=Pose.Drag;m.Phase=.7;m.DragFactor=1;m.DragAngle=.15;m.Yaw=.55;m.HeadYaw=.60;}
                if(col==3){m.Animation=Pose.Sleep;m.Phase=1.33;m.Curl=1;}
                if(col>=4){m.Animation=Pose.Morph;m.Phase=new double[]{.26,.40,.56,.708}[col-4];}
            }
            if(row==7) {
                m.Animation=Pose.Right; m.Yaw=.82+.08*Math.Sin(a); m.HeadYaw=.82; m.Beat=a;
                m.Time=2+.65*col/8; m.Walk=1; m.Run=.38; m.Spring=.56*Math.Cos(2*a);
                m.Flop=.42*Math.Sin(2*a-.48); m.Pitch=.135;
            }
            return m;
        }
    }
    internal static class ArtExport {
        static string Dir;
        static Rig rig;
        static readonly Rectangle rect=new Rectangle(0,0,320,320);
        static Bitmap Img(int n){return new Bitmap(n,n,PixelFormat.Format32bppArgb);}
        static Rectangle Bounds(Bitmap b) {
            var dat=b.LockBits(rect,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            int[] a=new int[320*320];Marshal.Copy(dat.Scan0,a,0,a.Length);b.UnlockBits(dat);
            int minX=320,maxX=0,minY=320,maxY=0;
            for(int i=0;i<a.Length;i++){
                if((uint)a[i]>>24<6)continue;
                int x=i%320,y=i/320;
                minX=Math.Min(x,minX);minY=Math.Min(y,minY);
                maxX=Math.Max(x,maxX);maxY=Math.Max(y,maxY);
            }
            if(minX>maxX||minY>maxY)throw new Exception("empty frame");
            return Rectangle.FromLTRB(minX,minY,maxX+1,maxY+1);
        }
        static int Fit(int min,int max,int cell){
            int start=160-cell/2;
            return Math.Max(max+3-cell,Math.Min(min-3,start));
        }
        static void Row(Graphics atlas, int id, int row, int start,int count,int cell,int size) {
            Bitmap[] images=new Bitmap[count];
            Rectangle frame=Rectangle.Empty;
            for(int k=0;k<count;k++) {
                images[k]=Img(320);
                using(Graphics g=Graphics.FromImage(images[k])) {
                    g.TranslateTransform(160,160);
                    rig.Draw(g,Motion.Sprite(id,row,start+k),size,true);
                }
                var part=Bounds(images[k]);
                if(part.Left<=0||part.Top<=0||part.Right>=rect.Width||part.Bottom>=rect.Height)
                    throw new Exception("source image clipped: "+id+" "+row+" "+(start+k));
                frame=k==0?part:Rectangle.Union(frame,part);
            }
            if(frame.Width>cell-6||frame.Height>cell-6){
                foreach(var x in images)x.Dispose();
                int next=(int)Math.Floor(size*(double)(cell-7)/Math.Max(frame.Width,frame.Height));
                if(next<60)throw new Exception("sprite too large: "+id+" "+row+" "+start+" "+frame+" "+next);
                Row(atlas,id,row,start,count,cell,next);
                return;
            }
            int ox=Fit(frame.Left,frame.Right,cell), oy=Fit(frame.Top,frame.Bottom,cell);
            for(int k=0;k<count;k++) {
                var dest=new Rectangle((start+k)*cell,row*cell,cell,cell);
                atlas.DrawImage(images[k],dest,new Rectangle(ox,oy,cell,cell),GraphicsUnit.Pixel);
                images[k].Dispose();
            }
            Console.WriteLine("id={0} row={1} first={2} size={3} delta={4}/{5}",id,row,start,size,160-cell/2-ox,160-cell/2-oy);
        }
        static void Save(Bitmap art,string filename) {
            var block=art.LockBits(new Rectangle(0,0,art.Width,art.Height),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
            byte[] data=new byte[block.Stride*art.Height];Marshal.Copy(block.Scan0,data,0,data.Length);
            art.UnlockBits(block);
            File.WriteAllBytes(Path.Combine(Dir,filename+".raw"),data);
        }
        [STAThread] static void Main(string[] args) {
            Dir=args[0];
            using(rig=new Rig { Sticker=false }) {
                for(int i=0;i<10;i++)using(var b=Img(1344)){
                    using(var g=Graphics.FromImage(b))for(int r=0;r<8;r++){
                        if(r==6) {
                            for(int k=0;k<4;k++)Row(g,i,r,k,1,168,110);
                            Row(g,i,r,4,4,168,110);
                        } else Row(g,i,r,0,8,168,110);
                    }
                    Save(b,"v"+i);
                }
            }
        }
    }
}
