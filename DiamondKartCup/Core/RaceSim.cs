using System;

namespace DiamondKartCup.Core
{
    public sealed class CompetitorRun
    {
        private readonly Track track;
        private readonly double[] elapsed;
        public double TotalTime => elapsed[elapsed.Length - 1];

        internal CompetitorRun(Track track, double[] elapsed)
        {
            this.track = track;
            this.elapsed = elapsed;
        }

        public double DistanceAt(double time)
        {
            if (time <= 0) return 0;
            if (time >= TotalTime) return track.Length;
            int index = Array.BinarySearch(elapsed, time);
            if (index >= 0) return index * track.Spacing;
            int next = ~index;
            int previous = next - 1;
            double fraction = (time - elapsed[previous]) / (elapsed[next] - elapsed[previous]);
            return (previous + fraction) * track.Spacing;
        }
    }

    public static class RaceSimulator
    {
        public static CompetitorRun Run(KartConfig cfg, Track track)
        {
            IPowertrain pt = cfg.CreatePowertrain();
            var st = new PowertrainState();
            st.Reset(cfg);

            double m = cfg.TotalMassKg;
            int n = track.Count;
            double ds = track.Spacing;
            double fTrac = SimConst.TractionAccel * m;
            double rolling = SimConst.Rolling * m * SimConst.G;
            double dragK = 0.5 * SimConst.AirDensity * SimConst.Cda;

            var vlim = new double[n];
            for (int i = 0; i < n; i++)
                vlim[i] = Math.Min(SimConst.TopSpeed, track.CornerSpeed[i] * cfg.Pilot.Skill);
            for (int pass = 0; pass < 2; pass++)
                for (int i = n - 1; i >= 0; i--)
                {
                    int nx = (i + 1) % n;
                    double lim = Math.Sqrt(vlim[nx] * vlim[nx] + 2.0 * SimConst.BrakeDecel * ds);
                    if (lim < vlim[i]) vlim[i] = lim;
                }

            var cum = new double[n + 1];
            double v = 0.5;
            double t = 0.0;

            for (int i = 0; i < n; i++)
            {
                double vNext = vlim[(i + 1) % n];
                double resist = dragK * v * v + rolling;
                double fAvail = pt.DriveForce(v, st, false) * SimConst.DrivelineEff;
                bool boosting = false;
                if (st.BoostLeftS > 0.0 && fAvail < fTrac && track.Curvature[i] < 0.012 && v < vNext * 0.98)
                {
                    double fb = pt.DriveForce(v, st, true) * SimConst.DrivelineEff;
                    if (fb > fAvail * 1.001) { fAvail = fb; boosting = true; }
                }
                double force = Math.Min(fAvail, fTrac);
                double a = (force - resist) / m;
                double v2 = v * v + 2.0 * a * ds;
                double v1 = v2 > 0.25 ? Math.Sqrt(v2) : 0.5;
                double used = force;
                if (v1 > vNext)
                {
                    v1 = vNext;
                    double need = m * (v1 * v1 - v * v) / (2.0 * ds) + resist;
                    used = Math.Max(0.0, Math.Min(need, force));
                }
                double vavg = 0.5 * (v + v1);
                double dt = ds / vavg;
                pt.Consume(used, vavg, dt, boosting, st);
                if (boosting) st.BoostLeftS -= dt;
                t += dt;
                cum[i + 1] = t;
                v = v1;
            }

            return new CompetitorRun(track, cum);
        }
    }
}
