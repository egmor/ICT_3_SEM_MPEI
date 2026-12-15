using System.Drawing;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class GameSession
    {
        public int PlayerBudget { get; set; }
        public Color PlayerColor { get; set; }
        public Color OpponentColor { get; set; }
        public Track Track { get; set; }
        public KartConfig PlayerConfig { get; set; }
        public KartConfig OpponentConfig { get; set; }
    }
}
