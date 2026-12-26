using System;

namespace DittoDesktop
{
    internal sealed partial class Rig
    {
        private void BuildC(int species)
        {
            Body();
            if (species == 7) CGhost();
            if (species == 8) CBear();
            if (species == 9) CMoon();
        }

        // Short, airy steps; the crown floats up a fraction after the feet tuck.
        private void CGhost()
        {
            const int grape = 0x9372db;
            double wave = Math.Sin(2.32 * Time);
            double hover = .65 + wave * .52 + Walk * (.7 - .64 * Math.Cos(2 * Beat));
            double hip = 1.25 * Walk * Math.Cos(Beat) - 1.1 * Turn;
            double y = 14.4 + hover;
            double z = .45 + 1.15 * Run;
            Ball(grape, hip * .32, y - 2.5, 0, 12.5, 10.5, 10.45, 2.7);

            // The dorsal spines and little curved tail read in profile and from behind.
            double twist = 1.75 * Math.Sin(Time * 2.12 - .8) - 2.8 * Turn;
            Limb(grape, 3 + hip, 7 + hover, -5, 3.9,
                9.7 + twist * .4, 6.8 + hover, -10.7, 3.1, 1.9);
            Limb(grape, 9.7 + twist * .4, 6.8 + hover, -10.7, 3.1,
                16 + twist, 7.7 + hover + Flop * 2.7 + wave, -14.5, .47);
            for (int n = 0; n < 3; n++)
            {
                double sy = y + 8 - 5.1 * n;
                Limb(grape, 0, sy, -6.6, 3.65,
                    .9 - Turn, sy + 3.6, -13.2 - n * .5, .37, 1.5);
            }

            for (int s = -1; s <= 1; s += 2)
            {
                double step = Walk * s * Math.Sin(Beat);
                double tuck = Walk * Math.Max(0, s * Math.Cos(Beat));
                double fx = 6.1 * s + hip, fy = 2.05 + .42 * hover + tuck * (2.95 + Run);
                double fz = 1.7 + step * 4.7 + Lift * 3.7;
                Limb(grape, 5.5 * s + hip, y - 7.6, -.52, 3.55, fx, fy, fz, 2.08, 1.4);
                Ball(grape, fx, fy, fz, 3.4, 2.0, 3.5);
                for (int j = -1; j <= 1; ++j)
                    Limb(grape, fx + j * 1.5, fy, fz + 1.55, 1.32,
                        fx + j * 2.15, fy - 1.47, fz + 3.9 - .8 * j * j, .32, .6);

                // Swept-back elbows on the run; the three fingers fan out on a leap.
                double reach = Lift * (1 - .14 * s);
                double mx = s * (14.84 + .92 * Walk + 1.21 * reach - 4.3 * Curl);
                double my = y - 2.5 + reach * 10.6 + Run * 3 + Flop * 1.2 +
                    .86 * s * Math.Sin(2.32 * Time - .45) - step * 1.45;
                double mz = 3.4 - step * 4 - 7.4 * Run + 3.4 * reach + 4.5 * Curl;
                Limb(grape, 9.6 * s, y + .4, 1, 3.85,
                    mx - .55 * s, my + 1.08 - reach * 2, mz - .9, 2.75, 1.42);
                Ball(grape, mx, my, mz, 2.8, 2.75, 2.62);
                for (int j = -1; j <= 1; ++j)
                    Limb(grape, mx + j * 1.45, my, mz + .8, 1.24,
                        mx + j * (2.08 + .57 * reach) + s * .48,
                        my + (reach * 2 - 1) * (3.85 - .52 * j * j),
                        mz + 1.7 - Run * 3.8, .35, .55);
            }

            Head(y, z);
            Ball(grape, 0, y + 2.1, z, 12.95, 11.75, 11.1, 3.5);
            for (int s = -1; s <= 1; s += 2)
            {
                double lean = .75 * Flop + 1.1 * Run + s * Turn;
                Limb(grape, s * 8.15, y + 7.5, -.26, 4.85,
                    s * (13.56 + lean + 1.25 * Curl), y + 16.8 - lean - 3.3 * Curl,
                    -1.72 - Run * 3.1 + .6 * s * wave, .72, 1.76);
            }
            for (int n = -1; n <= 1; ++n)
                Limb(grape, n * 4.2, y + 11.45 - n * n, -.7, 2.64,
                    n * 4.15 + 1.33 - Turn, y + 16.4 - 1.8 * n * n + .65 * Flop,
                    -2.5 - 1.6 * Run, .34, 1.1);
            Face(0, y + 4.25, z + 10.95, 4.8, 13.5);
            Body();
        }

        // A low, seated centre of mass. Each foot rolls forward before the belly catches up.
        private void CBear()
        {
            const int blue = 0x438399, cream = 0xffe4a0, pad = 0xc37c5a, bone = 0xfff9e8;
            double slow = Math.Sin(Time * 1.64);
            double shift = Walk * Math.Sin(Beat - .24) * 1.3;
            double sag = .31 * Spring + .45 * Walk * Math.Cos(Beat * 2 - .68);
            double breath = slow * .34 - sag;
            Ball(blue, shift, 12.42 + sag * .69, -.85, 14.7, 12.12 + .26 * sag, 11.8, 2.7);
            Ball(cream, shift, 13.2 + breath, 5.45 + .42 * breath, 11.55, 9.65, 7.33, 1.5);

            for (int s = -1; s <= 1; s += 2)
            {
                double kick = s * Walk * Math.Sin(Beat + .18);
                double lift = Walk * Math.Max(0, s * Math.Cos(Beat + .18));
                double fx = s * (10.8 - Walk * 2.25 - Curl * .8) + .61 * shift;
                double fy = 4.65 + lift * (2.94 + Run * 1.3) + Lift * 1.65;
                double fz = 8.2 - Walk * 3.5 + kick * 4.18;
                Limb(blue, s * 8.4 + shift, 7.4, 1.6, 5, fx, fy, fz - 1.5, 4.3, 1.35);
                Ball(cream, fx, fy, fz, 5.13, 4.65, 3.55);
                Ball(pad, fx + .24 * s, fy - 1.03, fz + 3.08, 2.58, 1.97, .68, .35);
                for (int j = -1; j <= 1; j++)
                {
                    double tx = fx + j * 2.42;
                    double ty = fy + 3.5 - .79 * j * j - j * s * .5;
                    Limb(bone, tx, ty, fz + 1.1, 1.01,
                        tx + .62 * (s+j), ty + 1.89, fz + 1.84, .31, .45);
                }

                double swing = s * Walk * Math.Sin(Beat - .58);
                double shoulder = 17.2 + sag;
                double mx = shift + s * (13.95 + .64 * slow - 3.78 * Curl - 1.6 * Lift);
                double my = shoulder + 2.64 + slow * .71 + Lift * 5.14 - Curl * 5.77 -
                    swing * 2.15 + s * Flop * .86;
                double mz = 1.15 + 2.22 * Lift + 8.4 * Curl - 4.47 * swing;
                Limb(blue, shift + s * 10.85, shoulder - 3, -.15, 4.64, mx, my, mz, 3.88, 1.57);
                for (int j = -1; j <= 1; j++)
                    Limb(bone, mx + s * (1.2 + 1.65 * j), my + 2.62 - j, mz + .2, .78,
                        mx + s * (1.87 + 2.01 * j), my + 4.12 - 1.3 * j, mz + .77, .24, .3);
            }

            double headY = 24.5 + .52 * sag + .3 * slow - Curl * 1.3;
            double headZ = 1.56 + Curl * 1.68 - Run * .61;
            Head(headY - 3, headZ);
            Ball(blue, 0, headY, headZ, 10.61, 9.57, 9.15, 2.68);
            Ball(cream, 0, headY - .91, headZ + 5.93, 8.33, 4.67, 4.26, 1.67);
            for (int s = -1; s <= 1; s += 2)
            {
                Limb(blue, 6.28 * s, headY + 5.04, headZ - 1, 3.27,
                    (9.09 + .54 * Flop) * s - .6 * Turn, headY + 9.2 - s * Turn * .6,
                    headZ - 1.8 - Run, .75, 1.15);
                // Two upward points in the cream mask leave the blue forehead visible.
                Limb(cream, 3.69 * s, headY + .95, headZ + 6.37, 3.37,
                    4.25 * s, headY + 5.19, headZ + 6.67, .93, 2.7);
            }
            Face(0, headY + 1.13, headZ + 9.85, 3.76, 11.65);
            Body();
        }

        // Tapered velvet ears with a gold band and individual delayed tip movement.
        private void CMoonEar(int s, double y, double z)
        {
            const int coat = 0x58618d, gold = 0xffd454;
            double flick = Math.Pow(Math.Max(0, Math.Cos(Time * 2.77 + s * .9)), 22) * (1 - Curl);
            double bend = Flop * 1.26 + Run * 1.32 + Turn * s * 1.22 + Curl * 3 + flick * 1.64;
            double x1 = s * 5.8, y1 = y + 5.3, z1 = z - 1.11;
            double x2 = s * (9.65 + bend * .34), y2 = y + 11.25 - bend * .38;
            double z2 = z1 - 1.64 - Run * 2.4 - Spring * .68;
            double x3 = s * (11.62 + bend * .67), y3 = y + 14.36 - bend * .66;
            double z3 = z2 - .68 - Run * 1.45;
            double x4 = s * (14.86 + bend), y4 = y + 17.63 - (bend > 0 ? bend * 1.22 : bend * .61);
            double z4 = z3 - 1.06 - Run * 2.58 + flick * 1.85;
            Limb(coat, x1,y1,z1,2.54, x2,y2,z2,3.21, 1.36);
            Limb(gold, x2,y2,z2,3.18, x3,y3,z3,2.65, .53);
            Limb(coat, x3,y3,z3,2.7, x4,y4,z4,.34, .76);
        }

        private void CMoon()
        {
            const int coat = 0x58618d, gold = 0xffd454;
            double cat = Walk * Math.Sin(Beat - .22);
            double roll = .51 * cat;
            double headY = 19.76 + .28 * Math.Sin(Time * 2.31) - .52 * Walk * Math.Cos(Beat * 2) - 1.96 * Curl;
            double headZ = 3.34 + Run * 1.54 + Curl * 2.3;
            Ball(coat, roll, 8.63, -2.9, 7.84, 7.61, 9.47, 1.83);
            Limb(coat, roll, 8.8, 1, 6.34, 0, 15.75, headZ - 1.3, 5.99, 1.65);

            // The large plume curves independently from its root as the hips turn.
            double wag = 1.39 * Math.Sin(Time * 2.76) + 1.66 * cat - Turn * 2.15;
            double swish = 2.39 * Math.Sin(Time * 2.76 - .87) + .9 * Flop;
            double tx = 10.17 + wag * .32 - Run * 3;
            double ty = 11.43 + swish * .27 + 1.73 * Lift;
            double tz = -9.96 - Run * 3.9;
            Limb(coat, 2.27,7.6,-8,2.36, tx,ty,tz,3.78, 1.37);
            Limb(coat, tx,ty,tz,3.78, tx+2.1,ty+1.65,tz-.6,3.91);
            Limb(gold, tx+2.1,ty+1.65,tz-.6,3.83, tx+4.76,ty+4.2,tz-1.5,3.12, .44);
            Limb(coat, tx+4.76,ty+4.2,tz-1.5,3.24, 18.41+wag*.48-Run*5,
                20.92+swish+Lift*1.61-6*Curl, tz-2.6-Run*3.22, .44);
            for (int s = -1; s <= 1; s += 2)
            {
                double reach = s * Math.Cos(Beat);
                double up = Math.Max(0, reach);
                double rearUp = Math.Max(0, -reach);
                double drive = Walk * s * Math.Sin(Beat);
                double hipX = s * (6.59 - Walk * 1.27) + roll;
                double ankleZ = -2.7 - drive * 4.51 - Walk * 2.77;
                double ankleY = 1.89 + rearUp * rearUp * Walk * 2.27;
                Ball(coat, hipX, 6.16, -3.31, 3.89, 4.47, 4.31, 1.16);
                Limb(coat, hipX,6.28,-4.13,2.62, hipX,ankleY,ankleZ,1.87);
                Ball(coat, hipX,ankleY,ankleZ+1,2.72,1.83,3.1);
                Ball(gold, hipX+s*3.33, 6.1, -3.37, .58, 2.65, 2.37, .4);
                Ball(coat, hipX+s*3.69, 6.1, -3.37, .43, 1.45, 1.24, .34);

                double ax = s * (3.29 + Lift * 3.38 + Walk * .89);
                double ay = 1.74 + up * up * Walk * 3.44 + Lift * 7.1;
                double az = 5.56 + drive * 4.8 + Lift * 5.73;
                Limb(coat, s*4.1,10.61,3.9,2.87, ax,ay,az,1.76, .88);
                Ball(coat, ax,ay,az+1,2.57,1.68,3);
                CMoonLegMark(s, ax, ay, az);
            }
            Head(headY-3.48,headZ);
            Ball(coat, 0,headY,headZ,10.74,9.47,9.44,1.44);
            CMoonEar(-1,headY,headZ);
            CMoonEar(1,headY,headZ);
            // The oval follows the curvature of the forehead.
            double px = 0, py = 0, pz = 0;
            for (int k = 0; k <= 12; k++)
            {
                double alpha = Math.PI * k / 6;
                double x = 1.93 * Math.Sin(alpha), y = 4.98 + 2.67 * Math.Cos(alpha);
                double z = Math.Sqrt(1 - x*x/115.35 - y*y/89.68) * 9.44;
                if (k != 0) Limb(gold, px, headY+py, headZ+pz, .72,
                    x, headY+y, headZ+z, .72, .13);
                px = x; py = y; pz = z;
            }
            Face(0, headY-.22, headZ+9.44, 4.35, 11.97);
            Body();
        }

        private void CMoonLegMark(int side, double ax, double ay, double az)
        {
            double x = (.58 * side * 4.1 + .42 * ax) + 2.06 * side;
            double y = .58 * 10.61 + .42 * ay;
            double z = .58 * 3.9 + .42 * az;
            Ball(0xffd454, x,y,z+.53, .57,1.94,1.47,.4);
            Ball(0x58618d, x+side*.32,y,z+.53, .4,.96,.73,.3);
        }
    }
}
