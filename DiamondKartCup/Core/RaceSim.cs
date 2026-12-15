using System;

namespace DiamondKartCup.Core
{
    public sealed class CompetitorRun
    {
        private readonly double spacing;
        private readonly double[] times;
        private readonly double startDelay;
        public double TotalTime => startDelay + times[^1];
        private double TrackLength => spacing * (times.Length - 1);

        internal CompetitorRun(double spacing, double[] times, double startDelay = 0)
        {
            this.spacing = spacing;
            this.times = times;
            this.startDelay = startDelay;
        }

        internal CompetitorRun WithStartDelay(double seconds) => new CompetitorRun(spacing, times, seconds);

        // Отставание по времени прохождения одной и той же точки круга.
        public double GapToLeader(double time, CompetitorRun leader)
        {
            double elapsed = Math.Clamp(time, 0.0, TotalTime);
            double distance = DistanceAt(elapsed);
            return Math.Max(0.0, elapsed - leader.TimeAtDistance(distance));
        }

        public bool Leads(CompetitorRun other, double time)
        {
            if (time >= TotalTime && time >= other.TotalTime) return TotalTime <= other.TotalTime;
            return DistanceAt(time) >= other.DistanceAt(time);
        }

        public double DistanceAt(double time)
        {
            double elapsed = time >= TotalTime ? times[^1] : time - startDelay;
            if (elapsed <= 0) return 0;
            if (elapsed >= times[^1]) return TrackLength;

            int index = Array.BinarySearch(times, elapsed);
            if (index >= 0) return index * spacing;
            int next = ~index;
            double fraction = (elapsed - times[next - 1]) / (times[next] - times[next - 1]);
            return (next - 1 + fraction) * spacing;
        }

        private double TimeAtDistance(double distance)
        {
            if (distance <= 0) return startDelay;
            if (distance >= TrackLength) return TotalTime;
            double sample = distance / spacing;
            int previous = Math.Min((int)sample, times.Length - 2);
            return startDelay + times[previous] + (sample - previous) * (times[previous + 1] - times[previous]);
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

            // На игровой трассе торможение начинается ближе к повороту.
            double brakeDecel = SimConst.BrakeDecel * (1.45 + (cfg.Pilot.BrakingSkill - 75) * 0.014);
            var vlim = new double[n];
            for (int i = 0; i < n; i++)
                vlim[i] = Math.Min(SimConst.TopSpeed, track.CornerSpeed[i] * cfg.Pilot.CornerSpeedFactor);
            for (int pass = 0; pass < 2; pass++)
                for (int i = n - 1; i >= 0; i--)
                {
                    int nx = (i + 1) % n;
                    double lim = Math.Sqrt(vlim[nx] * vlim[nx] + 2.0 * brakeDecel * ds);
                    if (lim < vlim[i]) vlim[i] = lim;
                }

            double v = 0.5;
            var times = new double[n + 1];

            for (int i = 0; i < n; i++)
            {
                double vNext = vlim[(i + 1) % n];
                double resist = dragK * v * v + rolling;
                double fAvail = pt.DriveForce(v, st) * SimConst.DrivelineEff;
                double launch = 1.0 + (cfg.Pilot.LaunchSkill - 75) * 0.014 * Math.Max(0.0, 1.0 - i * ds / 55.0);
                double force = Math.Min(fAvail, fTrac) * launch;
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
                pt.Consume(used, vavg, dt, st);
                times[i + 1] = times[i] + dt;
                v = v1;
            }

            return new CompetitorRun(ds, times);
        }
    }
}
