namespace Simball.v2.Models
{
    public class GameTeamStatus
    {
        public PlayerStatus P1Status { get; set; } = new();
        public PlayerStatus P2Status { get; set; } = new();
        public PlayerStatus P3Status { get; set; } = new();
        public PlayerStatus P4Status { get; set; } = new();
    }
}
