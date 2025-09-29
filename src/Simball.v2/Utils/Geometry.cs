using System;
using System.Numerics;
using Simball.v2.Models;

namespace Simball.v2.Utils
{
    public static class Geometry
    {
        /// <summary>
        /// Predicts where the ball will intersect the home goal line (x=0).
        /// </summary>
        /// <param name="ballStatus">Current status of the ball.</param>
        /// <returns>The intersection point (x, y) on the goal line, or null if it won't intersect.</returns>
        public static Vector2? PredictGoalLineIntersection(BallStatus ballStatus)
        {
            const int goalLineX = 0;

            // If the ball is not moving towards our goal, it won't intersect.
            if (ballStatus.Vx >= 0)
            {
                return null;
            }

            // Calculate the time it will take for the ball to reach the goal line.
            float timeToGoalLine = (float)(goalLineX - ballStatus.X) / ballStatus.Vx;

            // This should not happen given the Vx check, but as a safeguard.
            if (timeToGoalLine < 0)
            {
                return null;
            }

            // Calculate the projected Y position without considering wall bounces.
            float projectedY = ballStatus.Y + ballStatus.Vy * timeToGoalLine;

            // Handle wall bounces off the top and bottom walls.
            float finalY = projectedY;
            if (projectedY < 0 || projectedY > Constants.FieldHeight)
            {
                // Take the absolute value of the path relative to the field height.
                float yPath = Math.Abs(projectedY);
                
                // Determine how many full field heights the ball has traveled.
                int bounces = (int)Math.Floor(yPath / Constants.FieldHeight);
                
                // Get the remainder, which is the position within the field height.
                float remainder = yPath % Constants.FieldHeight;

                // If the number of bounces is odd, the ball is moving in the opposite direction.
                if (bounces % 2 == 1)
                {
                    finalY = Constants.FieldHeight - remainder;
                }
                else
                {
                    finalY = remainder;
                }
            }

            return new Vector2(goalLineX, finalY);
        }

        /// <summary>
        /// Calculates the Euclidean distance between two points.
        /// </summary>
        public static double Distance(Vector2 p1, Vector2 p2)
        {
            return Vector2.Distance(p1, p2);
        }
        
        public static double Distance(PlayerStatus p1, PlayerStatus p2)
        {
            return Distance(new Vector2(p1.X, p1.Y), new Vector2(p2.X, p2.Y));
        }

        public static double Distance(PlayerStatus p1, BallStatus p2)
        {
            return Distance(new Vector2(p1.X, p1.Y), new Vector2(p2.X, p2.Y));
        }
    }
}
