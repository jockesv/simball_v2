namespace Simball.v2.Models
{
    public class GameStatusExtended
    {
        public GameTeamStatus YourStatus { get; set; }
        public GameTeamStatus OpponentStatus { get; set; }
        public BallStatus BallStatus { get; set; }
        public string CorrelationId { get; set; }
        public bool YouScored { get; set; }
        public bool OpponentScored { get; set; }
        public bool KickoffSinceLastUpdate { get; set; }
        public int TimeLeftMS { get; set; }
        public int YourScore { get; set; }
        public int OpponentScore { get; set; }
    }
}
