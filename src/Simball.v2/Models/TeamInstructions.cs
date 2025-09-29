namespace Simball.v2.Models
{
    public class TeamInstructions
    {
        public PlayerInstructions P1Instructions { get; set; } = new();
        public PlayerInstructions P2Instructions { get; set; } = new();
        public PlayerInstructions P3Instructions { get; set; } = new();
        public PlayerInstructions P4Instructions { get; set; } = new();
    }
}
