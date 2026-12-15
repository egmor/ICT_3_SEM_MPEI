using System;
using System.Collections.Generic;
using System.Drawing;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class RaceEntry
    {
        public string Team { get; }
        public Color Color { get; }
        public KartConfig Kart { get; }
        public CompetitorRun Run { get; }
        public int Budget { get; }
        public bool IsPlayer { get; }

        public RaceEntry(string team, Color color, KartConfig kart, Track track, int budget, bool isPlayer = false)
        {
            Team = team;
            Color = color;
            Kart = kart;
            Run = RaceSimulator.Run(kart, track);
            Budget = budget;
            IsPlayer = isPlayer;
        }
    }

    internal sealed class GameSession
    {
        private static readonly string[] OpponentTeams = { "Apex", "Orion", "Vector", "Nova", "Pulse" };
        public RaceRules Rules { get; init; }
        public int PlayerBudget => Rules.PlayerBudget;
        public Color PlayerColor { get; init; }
        public Track Track { get; init; }
        public KartConfig PlayerConfig { get; set; }
        public KartConfig[] Opponents { get; init; }

        public bool IsRivalPilot(Pilot pilot) => Array.Exists(Opponents, kart => kart.Pilot == pilot);

        public RaceEntry[] BuildGrid()
        {
            var grid = new RaceEntry[Opponents.Length + 1];
            grid[0] = new RaceEntry("Diamond", PlayerColor, PlayerConfig, Track, PlayerBudget, true);
            var palette = new List<Color>(ColorUtil.Palette);
            for (int i = 0; i < Opponents.Length; i++)
            {
                Color color = palette[0];
                int best = -1;
                foreach (var candidate in palette)
                {
                    int nearest = int.MaxValue;
                    for (int j = 0; j <= i; j++)
                    {
                        var used = grid[j].Color;
                        int r = candidate.R - used.R, g = candidate.G - used.G, b = candidate.B - used.B;
                        nearest = Math.Min(nearest, r * r + g * g + b * b);
                    }
                    if (nearest <= best) continue;
                    best = nearest;
                    color = candidate;
                }
                grid[i + 1] = new RaceEntry(OpponentTeams[i], color, Opponents[i], Track, Rules.OpponentBudgets[i]);
                palette.Remove(color);
            }
            return grid;
        }
    }
}
