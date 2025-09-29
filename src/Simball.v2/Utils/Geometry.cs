using System;
using System.Numerics;
using Simball.v2.Models;

namespace Simball.v2.Utils
{
    public static class Geometry
    {
        /// <summary>
        /// Predicts where the ball will intersect the home goal line (x=0), accounting for wall bounces.
        /// Uses high-precision doubles for calculations.
        /// </summary>
        /// <param name="ballStatus">Current status of the ball.</param>
        /// <returns>The intersection point (x, y) on the goal line, or null if it won't intersect.</returns>
        public static Vector2? PredictGoalLineIntersection(BallStatus ball)
        {
            const double goalLineX = 0;
            const double fieldWidth = Constants.FieldWidth;
            const double fieldHeight = Constants.FieldHeight;

            double x = ball.X;
            double y = ball.Y;
            double vx = ball.Vx;
            double vy = ball.Vy;

            if (vx >= 0)
            {
                // Ball is not moving towards the home goal.
                return null;
            }

            // Simulate for a maximum number of bounces to prevent infinite loops
            for (int i = 0; i < 15; i++) 
            {
                // Time to hit vertical walls (goal line or opponent's wall)
                double t_goal = (goalLineX - x) / vx;
                double t_opponent_wall = (fieldWidth - x) / vx;

                // Time to hit horizontal walls
                double t_wall_y = double.PositiveInfinity;
                if (vy > 0)
                {
                    t_wall_y = (fieldHeight - y) / vy;
                }
                else if (vy < 0)
                {
                    t_wall_y = (0 - y) / vy;
                }

                // Find the minimum positive time to the next event
                double t_min = double.PositiveInfinity;
                if (t_goal > 1e-6) t_min = Math.Min(t_min, t_goal);
                if (t_opponent_wall > 1e-6) t_min = Math.Min(t_min, t_opponent_wall);
                if (t_wall_y > 1e-6) t_min = Math.Min(t_min, t_wall_y);

                if (double.IsPositiveInfinity(t_min))
                {
                    return null; // No collision possible
                }

                // If the next event is hitting the goal line
                if (Math.Abs(t_min - t_goal) < 1e-6)
                {
                    double y_at_goal = y + vy * t_goal;
                    if (y_at_goal >= 0 && y_at_goal <= fieldHeight)
                    {
                        return new Vector2((float)goalLineX, (float)y_at_goal);
                    }
                }

                // If we are here, a bounce will occur.
                // Advance time to the bounce point.
                x += vx * t_min;
                y += vy * t_min;

                // Reflect velocity based on which wall was hit
                if (Math.Abs(t_min - t_wall_y) < 1e-6)
                {
                    // Hit top or bottom wall
                    vy = -vy;
                }
                else // Hit a side wall
                {
                    vx = -vx;
                }
            }

            return null; // Could not predict within the bounce limit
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

        /// <summary>
        /// Calculates the time and position for a player to intercept the ball.
        /// </summary>
        /// <param name="playerStatus">The player's current status.</param>
        /// <param name="ballStatus">The ball's current status.</param>
        /// <param name="playerMaxSpeed">The maximum speed of the player.</param>
        /// <returns>A tuple with interception time and position, or null if no interception is possible.</returns>
        public static (float time, Vector2 position)? GetInterception(PlayerStatus playerStatus, BallStatus ballStatus, float playerMaxSpeed)
        {
            var playerPos = new Vector2(playerStatus.X, playerStatus.Y);
            var ballPos = new Vector2(ballStatus.X, ballStatus.Y);
            var ballVel = new Vector2(ballStatus.Vx, ballStatus.Vy);

            var deltaPos = playerPos - ballPos;

            float a = ballVel.LengthSquared() - playerMaxSpeed * playerMaxSpeed;
            float b = 2 * Vector2.Dot(deltaPos, ballVel);
            float c = deltaPos.LengthSquared();

            // If 'a' is close to zero, it means player and ball speeds are very similar.
            // This can be treated as a linear equation, but for simplicity, we'll only handle the quadratic case.
            if (Math.Abs(a) < 1e-6)
            {
                return null;
            }

            float discriminant = b * b - 4 * a * c;

            if (discriminant < 0)
            {
                // No real solution, interception is not possible.
                return null;
            }

            float t1 = (-b + (float)Math.Sqrt(discriminant)) / (2 * a);
            float t2 = (-b - (float)Math.Sqrt(discriminant)) / (2 * a);

            // We need the smallest positive time.
            float interceptionTime = -1;
            if (t1 > 0 && t2 > 0)
            {
                interceptionTime = Math.Min(t1, t2);
            }
            else if (t1 > 0)
            {
                interceptionTime = t1;
            }
            else if (t2 > 0)
            {
                interceptionTime = t2;
            }

            if (interceptionTime > 0)
            {
                // Also check if the interception is within a reasonable time frame (e.g., 10 seconds)
                if (interceptionTime > 10) return null;

                var interceptionPosition = ballPos + ballVel * interceptionTime;

                // We should also check for wall bounces here for a complete solution,
                // but we'll omit that for now to keep this step focused.

                // Check if interception is within field bounds.
                if (interceptionPosition.X >= 0 && interceptionPosition.X <= Constants.FieldWidth &&
                    interceptionPosition.Y >= 0 && interceptionPosition.Y <= Constants.FieldHeight)
                {
                    return (interceptionTime, interceptionPosition);
                }
            }

            return null;
        }

        /// <summary>
        /// Checks if the path between two points is clear of opponents.
        /// </summary>
        /// <param name="start">The starting point of the path.</param>
        /// <param name="end">The ending point of the path.</param>
        /// <param name="opponents">An enumerable of opponent players.</param>
        /// <param name="clearanceRadius">The minimum distance an opponent must be from the path.</param>
        /// <param name="ignoreBehind">If true, opponents behind the start point will be ignored.</param>
        /// <returns>True if the path is clear, false otherwise.</returns>
        public static bool IsPathClear(Vector2 start, Vector2 end, IEnumerable<PlayerStatus> opponents, float clearanceRadius, bool ignoreBehind = false)
        {
            var passVector = end - start;
            var passLength = passVector.Length();
            var passDirection = Vector2.Normalize(passVector);

            foreach (var opponent in opponents)
            {
                var opponentPos = new Vector2(opponent.X, opponent.Y);
                var vectorToOpponent = opponentPos - start;

                // Project the opponent's position onto the pass line.
                float projection = Vector2.Dot(vectorToOpponent, passDirection);

                // If we're ignoring opponents behind, and this one is behind, skip them.
                if (ignoreBehind && projection < 0)
                {
                    continue;
                }

                // If the projection is outside the bounds of the pass, the opponent is not in the way.
                if (projection < 0 || projection > passLength)
                {
                    continue;
                }

                // Calculate the perpendicular distance from the opponent to the pass line.
                float distanceToPath = (vectorToOpponent - projection * passDirection).Length();

                if (distanceToPath < clearanceRadius)
                {
                    return false; // Path is blocked.
                }
            }

            return true; // Path is clear.
        }
    }
}
