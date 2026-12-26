using System;

namespace DittoDesktop
{
    internal sealed partial class Rig
    {
        private void BuildA(int species)
        {
            Body();
            if (species == 1) APika();
            if (species == 5) AEevee();
            if (species == 6) APuff();
            Body();
        }

        // The foot travels back against the ground and lifts only on the return arc.
        private void AStep(int side, out double swing, out double lift)
        {
            double swingPhase = side * Math.Sin(Beat);
            double rising = Math.Max(0, side * Math.Cos(Beat));
            swing = Walk * swingPhase;
            lift = Walk * rising * rising * (3 - 2 * rising);
        }

        private void APika()
        {
            const int sun = 0xFFDA42, cocoa = 0xA55832, ink = 0x452E39, ruby = 0xFF4E52;
            double wag = Math.Sin(Time * 2.7) * .76 - Turn * 2.25 + Math.Sin(Beat - 1.5) * Walk;
            double drop = Flop * 1.9 - 3 * Run - 5 * Curl;
            double sweep = -11 - 3 * Run - Spring * 1.2;

            // The brown root, thin elbow and broad lightning blade lag at different rates.
            Limb(cocoa, 2, 6, -5, 1.5, 8 + wag * .25, 7.7, -9, 1.4);
            Limb(cocoa, 8 + wag * .25, 7.7, -9, 1.4, 6 + wag * .35, 10, -10, 1.2);
            Limb(sun, 6 + wag * .35, 10, -10, 1.5, 13 + wag * .6, 12 + drop * .28, sweep, 1.9);
            Limb(sun, 13 + wag * .6, 12 + drop * .28, sweep, 1.9,
                10 + wag * .7, 15 + drop * .48, sweep, 2.25);
            Limb(sun, 10 + wag * .7, 15 + drop * .48, sweep, 2.35,
                16 + wag, 20.2 + drop, sweep - 1, 3.1);
            Limb(sun, 15.8 + wag, 20 + drop, sweep - 1, 3,
                16.5 + wag, 24 + drop, sweep - 1.5, .65);
            Limb(sun, 14 + wag, 18.5 + drop, sweep - 1, 2.7,
                18.7 + wag, 17.6 + drop, sweep - 1, .65);

            Ball(sun, 0, 9, -.5, 10.1, 8.85, 8.65, 2.1);
            Ball(sun, 0, 13.2, .35, 9.1, 8.4, 7.9, 2);
            for (int stripe = 0; stripe < 2; stripe++)
                Ball(cocoa, 0, 9.1 + stripe * 3.8, -8.53 + stripe * .98, 5.6, 1.05, 1.02, .25);

            for (int s = -1; s <= 1; s += 2)
            {
                double step, up;
                AStep(s, out step, out up);
                double footY = 1.9 + up * (3.3 + Run) + Lift * (1.7 - s * .7);
                double footZ = 2.5 + (3.9 + 1.3 * Run) * step + 2.3 * Lift;
                double fx = s * (7.1 + Lift * 1.5);
                Limb(sun, s * 6, 6.5, -.1, 3.55, fx, footY + .3, footZ, 1.8, 1.7);
                Ball(sun, fx, footY, footZ + .4, 3.6, 1.88, 3.95);
                for (int k = -1; k <= 1; k++)
                    Ball(sun, fx + s * (k * 1.32 + .6), footY - .25, footZ + 3.55 - k * k * .36,
                        .93, .84, 1.1, .38);

                // A broad open stance relaxes into a running arm swing.
                double wave = Math.Sin(Time * 3.1 + s * .87);
                double palmY = 15.8 + 1.05 * wave + 6.8 * Lift - Walk * 5.2 - step * 2.7 - 6 * Curl;
                double palmX = s * (14.85 - Walk * 3.65 + .6 * wave - 7 * Curl);
                double palmZ = 3.4 + 5 * Curl - step * (5.5 + 2.4 * Run) - .7 * Lift;
                Limb(sun, s * 7.3, 11.8, 1.5, 3.05, palmX, palmY, palmZ, 2.1, 1.6);
                for (int k = -1; k <= 1; k++)
                    Limb(sun, palmX + s * k * .93, palmY + .7, palmZ, .9,
                        palmX + s * (k * 1.26 + .5), palmY + 2.21 - k * k * .45 - Walk,
                        palmZ + .13 - step, .51, .38);
            }

            Head(15, 1.3);
            Ball(sun, 0, 20.2, 1.5, 10.95, 8.75, 9.5, 2.3);
            Ball(sun, 0, 18.6, 2, 11.45, 6.5, 9.3, 2);
            for (int s = -1; s <= 1; s += 2)
            {
                double bend = Flop * 1.85 + .43 * Math.Sin(2.3 * Time + s) - Run * 1.3 - Curl * 5;
                double tx = s * (13.5 - bend * .52 - 1.3 * Lift) - Turn * 2.3;
                double ty = 36 + bend + s * Turn * 1.1;
                double tz = -1 - Run * 6.7 + s * Flop * 1.4 + .8 * Math.Sin(Time * 2 + s);
                double mx = .63 * tx + s * 2.33;
                double my = 26 + (ty - 26) * .56;
                Limb(sun, s * 5.7, 25, 1, 2.14, mx, my, .56 * tz, 2.27, 1.2);
                Limb(ink, mx + .24 * s, my + .31, .56 * tz, 2.16, tx, ty, tz, .47, .32);
                Ball(ruby, s * 8.25, 19.1, 7.73, 2.28, 2.35, 1.8, .2);
            }
            Face(0, 21.8, 10.85, 4.62, 12.9);
        }

        private void AEevee()
        {
            const int honey = 0xD68B52, chocolate = 0x714032, milk = 0xFFF0CA, chestnut = 0xBC693B;
            double wag = 1.2 * Math.Sin(Time * 2.9) + Walk * 1.8 * Math.Sin(Beat - .8) - Turn * 2.45;
            double raised = 1.8 * Flop - Run * 3.5 + Lift - Curl * 5;
            double x = 11.3 + wag, y = Math.Max(5.6, 13.4 + raised), z = -12.8 - 3 * Run;
            Limb(honey, .8, 7, -6.7, 2.12, x, y, z, 5.5, 1.75);
            Limb(honey, x, y, z, 5.35, x + 2.75, y + 4, z - 1, 4.13, 1.65);
            Limb(milk, x + 2.7, y + 4.45, z - 1, 4.3, x + 4, y + 10, z - 2.4, .52, 1);
            Limb(milk, x + 2.2, y + 4.2, z + 1.6, 2.65, x + 1.4, y + 1, z + 2.17, .56);
            Ball(honey, 0, 8.2, -2.6, 8.35, 7.6, 9.15, 2);
            for (int s = -1; s <= 1; s += 2)
            {
                // Diagonal pairs at a trot, fore/hind pairs in a gallop.
                for (int pair = -1; pair <= 1; pair += 2)
                {
                    double offset = pair < 0 ? Math.PI : 0;
                    double pace = Beat + offset + (s < 0 ? Math.PI * (1 - Run) + .55 * Run : 0);
                    double swing = Math.Sin(pace) * Walk;
                    double rising = Math.Max(0, Math.Cos(pace));
                    double lift = Walk * rising * rising;
                    double reach = (pair > 0 ? 5.25 : -3.8) + swing * (3.3 + Run * 1.7);
                    double wrist = 1.96 + lift * 3 + (pair > 0 ? 6.2 : .75) * Lift;
                    double paw = s * (pair > 0 ? 4.1 + Lift * 2.7 : 7.8 - Walk * 1.67);
                    if (pair > 0)
                    {
                        reach += Lift * 5 + Curl * 2;
                        Limb(honey, s * 4.9, 10.35, 4, 2.32, paw, wrist + .28, reach, 1.91, .92);
                    }
                    else
                    {
                        Ball(honey, s * 5.8, 5.3 + lift, -4.35, 4.1, 4.45, 4.8, 1.5);
                        Limb(honey, s * 6.2, 5.3 + lift, -5, 2.35, paw, wrist, reach, 1.98, 1);
                    }
                    Ball(honey, paw, wrist, reach + .65, 2.53, 1.94, 3.05);
                }
            }
            // Overlapping ruff tufts wrap all the way round the neck.
            Ball(milk, 0, 12.45, .85, 10.4, 4.8, 10.3, 1.55);
            for (int k = 0; k < 9; ++k)
            {
                double angle = k * 2 * Math.PI / 9, a = Math.Sin(angle), b = Math.Cos(angle);
                double f = .6 * Math.Sin(Time * 3 + k * .9) + Flop * .58;
                Limb(milk, 7.25 * a, 12.2 - b + f, 1.3 + 7.55 * b, 3.32,
                    11.3 * a, 10.2 - 3.3 * b + f, 1.2 + 9.4 * b, .8, 1.2);
            }

            Head(13.6, 2.1);
            Ball(honey, 0, 21, 2.5, 10.85, 8.55, 9.15, 1.72);
            Ball(honey, 0, 19, 2.76, 11.4, 6.7, 9.1, 1.86);
            for (int s = -1; s <= 1; s += 2)
            {
                double fold = 1.6 * Flop + .58 * Math.Sin(Time * 2.4 + s * 1.8) - 4.9 * Curl - 2.5 * Run;
                double ex = s * (15.5 - fold * .4) - Turn * 1.85;
                double ey = 36.6 + fold - Turn * s * 1.5;
                double ez = -.8 - 5.7 * Run - s * Turn * 2.25 - .8 * Spring;
                double mx = ex * .55 + s * 3, my = (ey + 23.8) * .5, mz = .5 * ez + .9;
                Limb(honey, s * 6.1, 23.8, 1.6, 2.42, mx, my, mz, 3.85, 1.6);
                Limb(honey, mx, my, mz, 3.85, ex, ey, ez, .52, 1.18);
                Limb(chocolate, s * 7.27, 25.43, 3.85, 1.24, mx, my, mz + 2.35, 2.32, .57);
                Limb(chocolate, mx, my, mz + 2.35, 2.32, ex * .85 + .15 * mx, ey * .85 + my * .15,
                    ez + 1.25, .33, .42);
            }
            for (int k=-1; k<=1; k++)
                Limb(honey, k * 2.3, 27.4, 5.2, 1.7, k * 2.9 + .9 - Turn, 30.6 - k * k + .5 * Flop, 4, .41, 1);
            Ball(chestnut, 0, 28.25, 3, 1.9, .91, 1.1);
            Face(0, 21.58, 11.76, 4.8, 13);
        }

        private void APuff()
        {
            const int pink = 0xFFABC9, blush = 0xFF82AB, curl = 0xFFB9D5, inner = 0x623A56;
            Ball(pink, 0, 15.56, 0, 14.42, 13.65, 13.47, 1.8);
            for (int s = -1; s <= 1; s += 2)
            {
                double step, lift;
                AStep(s,out step,out lift);
                double footY = 1.85 + 3.6 * lift + Lift * (2.3 - s);
                double footZ = 2.65 + step * 4.6 + Lift * 3.2;
                double footX = s * (6.9 + Lift * 2.2 - .46 * step);
                Limb(pink, s * 5.9, 6.8, 1.6, 2.65,
                    footX, footY + .37, footZ, 1.46, 1.15);
                Ball(pink, footX, footY, footZ, 3.55, 1.85, 4.34, 1.3);
                double sway = .53 * Math.Sin(Time * 3.1 + s) - step * 2.5;
                Limb(pink, s * 11.65, 14 + sway * .35, 5.9, 2.43, s * (12.3 + Lift * 3.8 - Curl * 4.4),
                    10.63 + sway + Lift * 10.2 + Curl, 7.84 - step * 3.7 + Curl * 2.9, 1.7, .59);
            }

            Head(15.56);
            for (int s = -1; s <= 1; s += 2)
            {
                double tipX = s * (13.3 + .36 * Flop + Curl * .55) - .7 * Turn;
                double tipY = 30.7 + .61 * Flop + s * Turn - 2.8 * Curl;
                double tipZ = .9 - 2.9 * Run;
                Limb(pink, s * 8.76, 24.38, .45, 4.65, tipX, tipY, tipZ, .9, 1.44);
                Limb(inner, s * 9.8, 25.7, 3.28, 2.14, tipX * .91, tipY - 1.61, tipZ + 1.44, .45, .25);
                Ball(blush, s * 8.5, 15.9, 10.63, 1.66, .73, .85, .38);
            }
            // A single tapered lock curls forward. The tip follows the crown with a small lag.
            double wave = .22 * Math.Sin(Time * 2.62) + .65 * Flop;
            double bend = -.45 * Turn;
            Limb(curl, 2.9, 27.25, 4.2, 3.12, -.6 + bend, 30.52 + wave, 6.4, 3.4, 1.1);
            Limb(curl, -.6 + bend, 30.52 + wave, 6.4, 3.4, -4.46 + bend, 28.31 + wave, 8.3, 3.08, .91);
            Limb(curl, -4.46 + bend, 28.31 + wave, 8.3, 3.08, -4 + bend, 25.21 + wave, 10.7, 2.63, .91);
            Limb(curl, -4 + bend, 25.21 + wave, 10.7, 2.63, -.94 + bend, 23.95 + wave, 11.69, 2.17, .88);
            Limb(curl, -.94 + bend, 23.95 + wave, 11.69, 2.17, 1.63 + bend, 25.14 + wave, 12.27, 1.54, .63);
            Limb(curl, 1.63 + bend, 25.14 + wave, 12.27, 1.54, 1.9 + bend, 27.25 + wave, 12.4, 1.16, .55);
            Limb(curl, 1.9 + bend, 27.25 + wave, 12.4, 1.16, .3 + bend, 27.57 + wave, 12.3, .54, .44);
            Face(0, 17.54, 13.34, 5.53, 15.3);
        }
    }
}
