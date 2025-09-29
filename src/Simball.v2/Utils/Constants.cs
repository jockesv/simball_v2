using System.Numerics;

namespace Simball.v2.Utils
{
    public static class Constants
    {
        public const int FieldWidth = 12000;
        public const int FieldHeight = 9000;
        public const int GoalWidth = 1500;
        public const int GoalPostTopY = (FieldHeight - GoalWidth) / 2; // 3750
        public const int GoalPostBottomY = (FieldHeight + GoalWidth) / 2; // 5250
        public static readonly Vector2 HomeGoalCenter = new(0, FieldHeight / 2);
        public static readonly Vector2 AwayGoalCenter = new(FieldWidth, FieldHeight / 2);
    }
}
