namespace Simball.v2.Models
{
    public class TeamSetup
    {
        public string Name { get; set; } = string.Empty;
        public TeamColors PrimaryColor { get; set; } = new();
        public TeamColors SecondaryColor { get; set; } = new();
    }
}
