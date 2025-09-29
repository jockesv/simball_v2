namespace Simball.v2.Models
{
    public class GameStatusExtended
    {
        public GameTeamStatus YourStatus { get; set; } = new();
        public GameTeamStatus OpponentStatus { get; set; } = new();
        public BallStatus BallStatus { get; set; } = new();
        public string CorrelationId { get; set; } = string.Empty;
        public bool YouScored { get; set; }
        public bool OpponentScored { get; set; }
        public bool KickoffSinceLastUpdate { get; set; }
        public int TimeLeftMS { get; set; }
        public int YourScore { get; set; }
        public int OpponentScore { get; set; }
    }
}
