using System;

namespace DittoDesktop
{
    internal sealed partial class Rig
    {
        private void BuildB(int species)
        {
            Body();
            switch (species)
            {
                case 2: BBulba(); break;
                case 3: BCharmander(); break;
                case 4: BSquirtle(); break;
            }
        }

        // Weight stays on the foot through the long backstroke. At speed the
        // toes tuck up and reach forward, with a little more time in the air.
        private void BStep(double phase, out double reach, out double up)
        {
            double airborne = Math.Max(0, Math.Sin(phase) - .13 + .33 * Run);
            up = Walk * airborne * (2.5 + 1.3 * Run);
            reach = -Math.Cos(phase) * Walk * (2.45 + 2.1 * Run);
        }

        private void BBulba()
        {
            const int mint = 0x65DEC1, teal = 0x238985, nail = 0xFFF4E1;
            double bob = .55 * Walk * Math.Sin(2 * Beat - .7);
            double load = bob + .65 * Spring - 1.3 * Curl;
            Ball(mint, 0, 8.7 + load, -1.8, 10.9, 6.8, 11.9, 2.2);

            // The bulb has more inertia than the torso. Its individual folds
            // converge at the crown and overlap like the layers of an onion.
            double bx = -1.85 * Turn + Walk * .7 * Math.Sin(Beat - .6);
            double by = 18.4 + load + .8 * Flop + .3 * Math.Sin(Time * 2.35);
            double bz = -6.1 - .95 * Run;
            Ball(0x67BA54, bx, by, bz, 11.6, 9.3, 9.3, 1.6);
            for (int s = -1; s <= 1; s += 2)
            {
                Limb(0x7DCE54, bx + s * 6.25, by + .3, bz - 1.0, 5.9,
                    bx * 1.45 + s * 2.25, by + 11.75, bz + .15, .63, 1.5);
                Limb(0x97E367, bx + s * 4.3, by - 1.7, bz + 2.9, 6.1,
                    bx * 1.4 + s * .55, by + 11.2 + s * .65, bz + .8, .66, 1.2);
            }
            Limb(0xA9E95E, bx, by + 1.2, bz - 4.3, 5.45,
                bx * 1.45, by + 12.9, bz - .75, .47, 1.35);

            // Diagonal pairs at a trot, offset hind contacts when ambling.
            for (int s = -1; s <= 1; s += 2)
            for (int limb = 0; limb < 2; ++limb)
            {
                bool front = limb == 0;
                double phase = Beat + (s < 0 ? Math.PI : 0) +
                    (front ? 0 : Math.PI + .7 * (1 - Run));
                double reach, up;
                BStep(phase, out reach, out up);
                double x = s * ((front ? 8.45 : 9.85) + .25 * up + Lift * 1.4);
                double z = (front ? 7.0 : -7.3) + reach + (front ? 4.8 : -2.3) * Lift;
                double y = 2.35 + up + Lift * (front ? 4.2 : 1.4);
                Limb(mint, s * (front ? 7.7 : 8.75), 7.35 + load, front ? 4 : -6.35,
                    front ? 3.85 : 4.1, x, y, z, 2.32, 1.35);
                Ball(mint, x, y, z, 3.45, 2.38, 3.5, 1.6);
                Ball(teal, x + s * 2.27, y + 1.38, z + 1.28, .88, 1.32, 1.19, .25);
                for (int k = -1; k <= 1; k++)
                    Ball(nail, x + k * 1.42, y - 1.28, z + 2.58 - .42 * k * k,
                        .68, .8, 1.02, .1);
            }

            Head(13, 5.3);
            double h = 15.55 + load + .5 * Lift - 1.55 * Curl;
            double zc = 6.4 + 1.15 * Run + .75 * Curl;
            Ball(mint, 0, h, zc, 12.3, 9.1, 9.55, 1.5);
            Ball(mint, 0, h - 2.55, zc + .1, 11.55, 6.85, 9.45, 1.5);
            for (int s = -1; s <= 1; s += 2)
            {
                double tuck = Curl * 2.8 - Flop * .85 + .45 * s * Turn;
                Limb(mint, s * 7.5, h + 3.8, zc - .5, 3.85,
                    s * (11.4 + .27 * tuck), h + 8.4 - tuck, zc - 1.5, .82, 2.2);
            }
            // Asymmetric forehead markings follow the curved surface.
            Limb(teal, -.72, h + 4.68, zc + 6.69, 1.94, 1.32, h + 6.57,
                zc + 5.44, 1.77, .8);
            Ball(teal, -4.65, h + 3.3, zc + 7.62, 1.12, 1.33, .99, .2);
            Ball(teal, 2.81, h + 2.91, zc + 8.21, 1.2, 1.04, .96, .2);
            Face(0, h - .37, zc + 9.66, 5.58, 14.9);
            Body();
        }

        private void BCharmander()
        {
            const int skin = 0xFF984F, belly = 0xFFE696, claw = 0xFFF3DC;
            double sway = .8 * Math.Sin(Beat - .33) * Walk;
            double bob = -.62 * Walk * Math.Cos(Beat * 2 + .12) + .5 * Spring;
            double chest = 10.0 + bob - Curl * 1.7;
            Ball(skin, 0, chest, 0, 8.35, 9.45, 7.35, 2.3);
            Limb(skin, 0, chest + .9, .1, 6.4, sway, chest + 9.5, 1.5 + Run, 5.65, 2.8);
            Ball(belly, 0, chest - .76, 4.94, 6.2, 7.61 - .86 * Curl, 3.36, .65);

            // Phase delay increases from the tail root to the flame. Braking
            // lifts the tip while a fast run streams it out behind the body.
            double sweep = 1.45 * Math.Sin(Time * 2.3) + Flop + 1.6 * Turn;
            double tailX = 15.8 + sweep - Run * 4.2 - Curl * 1.8;
            double tailY = 12.15 + .74 * Math.Sin(Time * 2.7 - .7)
                - Flop * 1.9 + Lift * 2.4 - Run * 3.7 - Curl * 3.6;
            double tailZ = -6.65 - 8.4 * Run + Curl * 7.25 - Turn * 2.95;
            double midY = 5.4 + .4 * bob - 1.15 * Flop;
            Limb(skin, .2, chest - 2.85, -3.2, 4.6, 5.85, midY, -9.1, 2.7, 1.8);
            Limb(skin, 5.85, midY, -9.1, 2.7, tailX * .76, midY + 1.6,
                tailZ - 2.0, 1.93, 1.55);
            Limb(skin, tailX * .76, midY + 1.6, tailZ - 2.0, 1.93,
                tailX, tailY, tailZ, 1.19, 1.5);
            double fire = .58 * Math.Sin(Time * 13.4) + .36 * Math.Cos(Time * 19.3);
            double fx = tailX + .5 * Math.Cos(Time * 9.4);
            double fy = tailY + 2.08;
            Ball(0xFF4533, fx, fy, tailZ, 3.64, 3.88, 3.22);
            Limb(0xFF4533, fx, fy + .7, tailZ, 3.29,
                fx + .7 + fire, fy + 6.16 + fire, tailZ - 2 * Run, .38, 1.1);
            Limb(0xFF7E26, fx + .59, fy + .2, tailZ + .5, 2.82,
                fx - 1.65 + .48 * fire, fy + 4.25 - fire, tailZ + 1.25, .26);
            for (int s = -1; s <= 1; s += 2)
                Limb(0xFFDF56, fx, fy - .82, tailZ + s * 2.52, 1.7, fx + fire * .85,
                    fy + 2.35, tailZ + s * 2.64, .32, .4);

            for (int s = -1; s <= 1; s += 2)
            {
                double phase = Beat + (s < 0 ? Math.PI : 0);
                double reach, up;
                BStep(phase, out reach, out up);
                double x = s * (6.8 + .25 * up - 1.75 * Curl);
                double z = 2.0 + reach - Run * .78 + s * Lift * 1.95;
                double y = 2.1 + up + .68 * Lift;
                Limb(skin, s * 5.15, chest - 3.15, -.75, 4.15, x, y + 1.3, z - 1.3, 2.8, 1.35);
                Ball(skin, x, y, z, 3.6, 2.1, 3.85, 1.2);
                for (int k = -1; k <= 1; k++)
                    Limb(claw, x + k * 1.53, y - .51, z + 2.5 - k*k*.48, .79,
                        x + k * 1.82, y - 1.21, z + 4.1 - k*k*.61, .23, .2);
                double arm = Math.Cos(phase - .27) * Walk;
                double handX = s * (11.3 + Lift - 5.95 * Curl);
                double handY = chest + 1.8 + Lift * 7.9 + arm * 1.6 + Flop * .44;
                double handZ = 2.36 + arm * 4.8 + Curl * 4.4;
                Limb(skin, s * 5.7, chest + 4, .18, 2.79, handX, handY, handZ, 2.11, 1.1);
                for (int k = -1; k <= 1; k++)
                    Limb(skin, handX, handY + k * .82, handZ, .91,
                        handX + s * (2.01 - .5 * k*k - .9 * Lift), handY + k * 1.34 + 2.16 * Lift - .48,
                        handZ + .91, .43);
            }

            Head(17.6, 1.3);
            double h = chest + 13.42 - Curl * 3.3;
            double hz = 1.28 + 2.4 * Run + Curl * 2.55;
            Ball(skin, sway, h, hz, 9.6, 9.95, 9.28, 1.9);
            Ball(skin, sway, h - 2.32, hz + 1.24, 10.08, 6.88, 9.03, 1.7);
            Face(sway, h + .72, hz + 9.58, 5.05, 10.9);
            Body();
        }

        // Project the six shell seams onto the curved chest. Small tapered
        // strokes stop just inside the ivory border of the shell.
        private void BSeam(double cx, double cy, double x1, double y1, double x2, double y2)
        {
            const int ochre = 0xC87930;
            double x = x1, y = y1;
            double z = 2.62 + 4.75 * Math.Sqrt(Math.Max(.01, 1 - (x*x + y*y)/81));
            for (int i = 1; i <= 3; i++)
            {
                double nx = x1 + (x2 - x1) * i / 3, ny = y1 + (y2 - y1) * i / 3;
                double nz = 2.62 + 4.75 * Math.Sqrt(Math.Max(.01, 1 - (nx*nx + ny*ny)/81));
                Limb(ochre, cx + x, cy + y, z, .34, cx + nx, cy + ny, nz, .34, .15);
                x = nx; y = ny; z = nz;
            }
        }

        private void BSquirtle()
        {
            const int water = 0x73CCEB, rim = 0xFFF3CD;
            double rock = .72 * Walk * Math.Sin(Beat - .25);
            double chest = 10.65 - Walk * .6 * Math.Cos(Beat * 2) - Curl * 1.6 + .36 * Spring;
            double sway = 1.45 * Math.Sin(Time * 2.85 + .6) + Flop * 1.34 - Turn * .85;

            // Curled tail winds around a darker recessed centre.
            double tx = 13.45 - Run * 3.95 + .55 * sway;
            double ty = 8.37 + sway - Curl * 2.44;
            double tz = -5.64 - Run * 8.4;
            Limb(water, 1.9, chest - 5.15, -4.55, 2.27, tx - 1.5, ty - .23, tz, 3.32, 1.3);
            Ball(water, tx, ty, tz, 4.84, 4.64, 3.92);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                double ax = 0, ay = 0, az = 0;
                for (int i = 0; i <= 8; i++)
                {
                    double t = i * .663 + .24 * sway;
                    double r = 3.95 - .398 * i;
                    double x = tx - r * Math.Cos(t), y = ty + r * Math.Sin(t);
                    double z = tz + sign * (3.93 * Math.Sqrt(1 - r*r / 22.55) - .04);
                    if (i > 0) Limb(0x368BC7, ax, ay, az, .38, x, y, z, .38, .2);
                    ax = x; ay = y; az = z;
                }
            }

            Ball(0x955033, rock, chest, -2.25, 10.36, 10.14, 7.78);
            Ball(0xBA7042, rock, chest, -2.58, 9.84, 9.61, 7.89);
            Ball(rim, rock, chest, 0, 10.77, 10.29, 4.9);
            Ball(0xFFD26C, rock, chest, 2.55, 9, 9, 4.75);
            BSeam(rock, chest, 0, 8.6, 0, 1.35);
            BSeam(rock, chest, 0, 1.35, -5.9, 1.35);
            BSeam(rock, chest, 0, 1.35, 5.9, 1.35);
            BSeam(rock, chest, 0, -3.05, -5.9, 1.35);
            BSeam(rock, chest, 0, -3.05, 5.9, 1.35);
            BSeam(rock, chest, 0, -3.05, 0, -8.6);
            for (int s = -1; s <= 1; s += 2)
            {
                double phase = Beat + (s < 0 ? Math.PI : 0);
                double reach, up;
                BStep(phase, out reach, out up);
                double x = s * (7.97 + .26 * up - 2.3 * Curl);
                double y = 2.76 + up + Lift * (1.3 + s * .67);
                double z = 3.78 + reach - 2.65 * Run;
                Limb(water, rock + s * 6.1, chest - 4.75, 2.64, 2.91, x, y, z, 2.42, 1.22);
                Ball(water, x, y, z + .73, 3.37, 2.74, 3.49);
                double arm = Walk * Math.Cos(phase - .41);
                double hx = rock + s * (11.16 + Lift * .94 - 4.75 * Curl);
                double hy = chest + 2.1 + arm * 1.55 + Lift * 6.58 + Flop * .4;
                double hz = 4.24 + arm * 5.2 + 2.4 * Curl;
                Limb(water, rock + s * 7.45, chest + 4.8, 2.66, 2.92, hx, hy, hz, 2.98, 1);
                for (int k = -1; k <= 1; k++)
                {
                    Limb(water, x + k * 1.3, y - .64, z + 2.56, 1.16,
                        x + k * 1.91, y - 1.8, z + 4.54 - k*k*.62, .36);
                    Limb(water, hx + k * 1.19, hy, hz + 1, 1.27, hx + s * 1.32 + k * 1.78,
                        hy - 1.83 + Lift * 4.1, hz + 2.7 - k*k*.43, .52);
                }
            }
            Head(17.5, 1.75);
            double h = chest + 13.77 - 2.9 * Curl;
            double front = 2.31 + 2.22 * Run + 2.03 * Curl;
            Ball(water, rock, h, front, 10.56, 9.07, 9.92, 1.3);
            Ball(water, rock, h - 2.18, front + .73, 10.62, 6.95, 9.54, 1.6);
            Face(rock, h + .26, front + 10.03, 5.23, 11.58);
            Body();
        }
    }
}
