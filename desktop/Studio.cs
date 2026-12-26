#if TEST
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace DittoDesktop
{
    internal static class Studio
    {
        // A single icon family for the tray and Windows Explorer, drawn from the
        // same rig as the pet. Emit classic BGRA icons for the Framework compiler.
        static void IconFamily()
        {
            int[] sizes={16,20,24,32,40,48,64};
            using(var file=File.Create(@"obj\paper.ico"))
            using(var writer=new BinaryWriter(file))
            using(var rig=new Rig())
            {
                writer.Write((short)0);writer.Write((short)1);writer.Write((short)sizes.Length);
                int pos=6+sizes.Length*16;
                foreach(int s in sizes)
                {
                    int bytes=40+s*s*4+((s+31)/32)*4*s;
                    writer.Write((byte)s);writer.Write((byte)s);writer.Write((short)0);
                    writer.Write((short)1);writer.Write((short)32);writer.Write(bytes);writer.Write(pos);
                    pos+=bytes;
                }
                foreach(int s in sizes)
                using(var art=new Bitmap(s,s,PixelFormat.Format32bppArgb))
                {
                    using(Graphics g=Graphics.FromImage(art))
                    {
                        g.TranslateTransform(s*.50f,s*.51f);
                        rig.Preview(g,0,-.08,(int)Math.Round(s*.86));
                    }
                    writer.Write(40);writer.Write(s);writer.Write(s*2);
                    writer.Write((short)1);writer.Write((short)32);
                    writer.Write(0);writer.Write(s*s*4);writer.Write(new byte[16]);
                    byte[] and=new byte[((s+31)/32)*4*s];
                    for(int y=0;y<s;y++)for(int x=0;x<s;x++)
                    {
                        var color=art.GetPixel(x,s-1-y);
                        writer.Write(color.ToArgb());
                        if(color.A==0)and[(s+31)/32*4*y+x/8]|=(byte)(128>>(x%8));
                    }
                    writer.Write(and);
                }
            }
        }
        private static double S(double t)
        {
            t=Math.Max(0,Math.Min(1,t));
            return t*t*(3-2*t);
        }
        private static Point PathAt(double t)
        {
            double x=366,y=164;
            double a=Math.PI*2*S((t-.51)/3.15);
            x+=246*Math.Sin(a);
            y-=70*(1-Math.Cos(a))*.48;
            y+=72*Math.Sin(a*2);
            x+=228*S((t-4.96)/.53)-455*S((t-5.69)/.5)+227*S((t-6.24)/.55);
            y+=56*Math.Sin(2*Math.PI*S((t-4.96)/1.83));
            double b=2*Math.PI*S((t-9.12)/3.02);
            x-=211*Math.Sin(b);
            y+=83*Math.Sin(2*b);
            x+=178*S((t-13.1)/.52)-356*S((t-13.72)/.59)+178*S((t-14.4)/.63);
            y+=48*Math.Sin(2*Math.PI*S((t-13.1)/1.93));
            return new Point((int)Math.Round(x),(int)Math.Round(y));
        }
        private static void Pointer(Graphics g,Point p,bool clicked)
        {
            PointF[] a={new PointF(0,0),new PointF(1,32),new PointF(9,25),new PointF(15,38),
                        new PointF(21,35),new PointF(15,22),new PointF(26,22)};
            var save=g.Save();
            g.TranslateTransform(p.X,p.Y);
            g.SmoothingMode=SmoothingMode.AntiAlias;
            if(clicked)g.ScaleTransform(.82f,.82f);
            using(Pen pen=new Pen(Color.FromArgb(248,247,243),3))
            {
                pen.LineJoin=LineJoin.Round;
                g.FillPolygon(clicked?Brushes.Goldenrod:Brushes.Black,a);
                g.DrawPolygon(pen,a);
            }
            g.Restore(save);
        }
        private static void Lineup()
        {
            using(Rig rig=new Rig())
            using(Bitmap image=new Bitmap(1080,360))
            using(Graphics g=Graphics.FromImage(image))
            using(Font font=new Font("Microsoft YaHei UI",19,FontStyle.Regular,GraphicsUnit.Pixel))
            using(Brush ink=new SolidBrush(Color.FromArgb(46,45,43)))
            using(StringFormat align=new StringFormat{Alignment=StringAlignment.Center})
            {
                g.Clear(Color.FromArgb(235,235,235));
                g.SmoothingMode=SmoothingMode.AntiAlias;
                string[] names={"跟随","弹跳","分身","泡泡","拉伸","休息"};
                int[] ticks={1000,251,502,648,645,14300};
                Point pt=new Point(640,456);
                Rectangle world=new Rectangle(0,0,1440,900);
                for(int i=0;i<6;i++)
                {
                    Motion motion=new Motion(new Options());
                    motion.Tick(pt,world,1,3000);
                    if(i==1 || i==4)motion.Input(1,0,pt,3000,1);
                    if(i==1)motion.Input(2,0,pt,3001,1);
                    if(i==2)motion.Input(4,0,pt,3000,1);
                    if(i==3)motion.Input(16,0,pt,3000,1);
                    for(int t=10;t<=ticks[i];t+=10)
                    {
                        Point a=pt;
                        if(i==0) a=new Point(pt.X-t/4,pt.Y+t/3);
                        if(i==4) a=new Point(pt.X+t/4,pt.Y+t/6);
                        motion.Tick(a,world,1,3000+t);
                    }
                    g.ResetTransform();
                    g.TranslateTransform(i*172+110,120);
                    rig.Draw(g,motion,i==4?89:103,true);
                    g.ResetTransform();
                    g.DrawString(names[i],font,ink,i*172+110,197,align);
                }
                g.DrawLine(Pens.LightGray,44,248,1036,248);
                for(int i=0;i<10;i++)
                {
                    g.ResetTransform();g.TranslateTransform(90+i*100,299);
                    rig.Preview(g,i,i%2==0?.24:-.3,57);
                }
                image.Save(@"obj\lineup.png",ImageFormat.Png);
            }
        }
        private static void Reel(string ffmpeg)
        {
            const int width=960,height=540;
            var bounds=new Rectangle(0,0,width,height);
            var world=new Rectangle(-520,-520,2300,1800);
            var opts=new Options { Size=48 };
            var m=new Motion(opts);
            using(var process=Process.Start(new ProcessStartInfo(ffmpeg,
                "-hide_banner -v error -y -f rawvideo -pix_fmt bgra -s 960x540 -r 50 -i pipe:0 -an -c:v libx264 -preset veryfast -crf 16 -pix_fmt yuv420p -movflags +faststart obj/DittoMotion.mp4")
                {UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true}))
            using(Rig rig=new Rig())
            using(Bitmap frame=new Bitmap(width,height,PixelFormat.Format32bppArgb))
            using(Graphics g=Graphics.FromImage(frame))
            using(Brush paper=new SolidBrush(Color.FromArgb(235,235,235)))
            using(Font label=new Font("Microsoft YaHei UI",19,FontStyle.Regular,GraphicsUnit.Pixel))
            using(Brush ink=new SolidBrush(Color.FromArgb(32,31,29)))
            using(StringFormat format=new StringFormat{Alignment=StringAlignment.Center})
            {
                byte[] data=new byte[width*height*4];
                for(int f=0;f<845;f++)
                {
                    double time=f*.02;
                    Point point=PathAt(time);
                    long now=f*20+3000;
                    if(f==199 || f==242 || f==621) m.Input(1,0,point,now,2.5);
                    if(f==203 || f==332 || f==625) m.Input(2,0,point,now,2.5);
                    if(f==353) m.Input(0x400,-120,point,now,2.5);
                    if(f==404) m.Choose(1,now);
                    if(f==762) m.Choose(0,now);
                    m.Tick(point,world,2.5,now);
                    g.ResetTransform();g.FillRectangle(paper,bounds);
                    g.TranslateTransform(m.Center.X,m.Center.Y);
                    rig.Draw(g,m,120,true);
                    g.ResetTransform();
                    Pointer(g,point,m.Down);
                    string name=f<199?"移动  ·  转身跟随":f<242?"单击  ·  弹跳":f<342?"拖拽  ·  拉伸与回弹":
                        f<404?"滚轮  ·  翻滚":f<452?"双击  ·  变身":f<620?"移动  ·  耳朵和尾巴的惯性":
                        f<657?"单击  ·  弹跳":f<762?"移动  ·  急停转向":"变回原形";
                    g.DrawString(name,label,ink,width/2,476,format);
                    g.Flush();
                    BitmapData block=frame.LockBits(bounds,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
                    Marshal.Copy(block.Scan0,data,0,data.Length);
                    frame.UnlockBits(block);
                    process.StandardInput.BaseStream.Write(data,0,data.Length);
                }
                process.StandardInput.Close();process.WaitForExit();
                if (process.ExitCode!=0) throw new InvalidOperationException("Video encoding failed");
            }
        }
        internal static void Proof()
        {
            IconFamily();
            Lineup();
            string ffmpeg=Environment.GetEnvironmentVariable("DITTO_REEL_ENCODER");
            if (!String.IsNullOrEmpty(ffmpeg)) Reel(ffmpeg);
            using(Rig rig=new Rig())
            using(Bitmap sheet=new Bitmap(1036,1400))
            using(Graphics g=Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(235,235,235));
                double[] views={0,.66,1.5,2.38,3.14,-.69,0};
                for(int i=0;i<10;i++)
                for(int j=0;j<7;j++)
                {
                    if(j==6)g.FillRectangle(Brushes.DimGray,148*j,140*i,148,140);
                    g.ResetTransform();
                    g.TranslateTransform(j*148+74,i*140+80);
                    rig.Preview(g,i,views[j],j==6?36:106,1.17,j==5?.96:0);
                    g.ResetTransform();
                }
                sheet.Save(@"obj\proof.png",ImageFormat.Png);
                g.Clear(Color.FromArgb(246,241,235));
                for(int row=0;row<10;row++)
                {
                    var o=new Options { FormIndex=row==8?1:0 };
                    var m=new Motion(o);
                    Rectangle area=new Rectangle(0,0,1600,900);
                    Point a=new Point(650,412);
                    int t=0;
                    for(;t<14400;t+=10) m.Tick(a,area,1,t);
                    m.Reset(t);m.Tick(a,area,1,t);
                    if(row==0 || row==8){m.Input(1,0,a,t,1);m.Input(2,0,a,t,1);}
                    if(row==1)m.Input(4,0,a,t,1);
                    if(row==2)m.Input(16,0,a,t,1);
                    if(row==3)m.Choose(1,t);
                    if(row==4)m.Input(1,0,a,t,1);
                    if(row==5)m.Input(0x400,-120,a,t,1);
                    int period=new[]{630,1250,1480,900,1250,820,1200,1400,630,15400}[row];
                    for(int j=0;j<7;j++)
                    {
                        int fin=(int)((j+.3)*period/7);
                        for(;t<14400+fin;t+=10)
                        {
                            int f=t-14400;
                            if(row==6)a=new Point(650+(int)(220*Math.Sin(.006*f)),410+(int)(158*Math.Cos(.006*f)));
                            if(row==7)a=new Point(650+Math.Min(f,420),410+Math.Min(f,420)/2);
                            m.Tick(a,area,1,t);
                        }
                        g.ResetTransform();g.TranslateTransform(j*148+74,row*140+84);
                        rig.Draw(g,m,98,true);
                    }
                }
                g.ResetTransform();sheet.Save(@"obj\poses.png",ImageFormat.Png);
                Stopwatch s=Stopwatch.StartNew();
                for(int i=0;i<200;i++)
                {
                    g.ResetTransform();g.TranslateTransform(50,50);
                    rig.Preview(g,i%10,i*.02,36,i*.24,.8);
                }
                Console.WriteLine("Mean render ms @36 = {0:F3}",s.Elapsed.TotalMilliseconds/200);
            }
        }
    }
}
#endif
