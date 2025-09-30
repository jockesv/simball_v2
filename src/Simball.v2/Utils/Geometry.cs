using System;
using System.Numerics;
using Simball.v2.Models;

namespace Simball.v2.Utils
{
    public static class Geometry
    {
        /// <summary>
        /// Predicts where and when the ball will intersect the home goal line (x=0), with wall bounces (top/bottom) only.
        /// Returns (onTarget, point, time). onTarget indicates inside goal posts.
        /// </summary>
        public static (bool onTarget, Vector2 point, double time)? PredictGoalLineIntersectionDetailed(BallStatus ball)
        {
            double goalLineX = 0;
            double fieldHeight = Constants.FieldHeight;
            double x = ball.X;
            double y = ball.Y;
            double vx = ball.Vx;
            double vy = ball.Vy;

            if (vx >= 0) return null; // Not moving toward home goal.

            // Limit bounces to avoid infinite loop.
            for (int bounce = 0; bounce < 20; bounce++)
            {
                // Time to potential goal line crossing (linear)
                double tGoal = (goalLineX - x) / vx; // vx < 0 => positive time
                double yAtGoal = y + vy * tGoal;

                // If yAtGoal outside field, that crossing is not physically reachable before a wall bounce.
                if (tGoal <= 0) tGoal = double.PositiveInfinity;
                if (yAtGoal < 0 || yAtGoal > fieldHeight) tGoal = double.PositiveInfinity;

                // Time to horizontal wall
                double tWall = double.PositiveInfinity;
                if (vy > 0)
                {
                    tWall = (fieldHeight - y) / vy; // bottom wall
                }
                else if (vy < 0)
                {
                    tWall = (0 - y) / vy; // top wall (vy<0 => positive)
                }
                if (tWall <= 0) tWall = double.PositiveInfinity;

                if (tGoal < tWall)
                {
                    // Goal line happens first
                    bool onTarget = yAtGoal >= Constants.GoalPostTopY && yAtGoal <= Constants.GoalPostBottomY;
                    return (onTarget, new Vector2(0, (float)yAtGoal), tGoal);
                }

                if (double.IsPositiveInfinity(tWall))
                {
                    return null; // Cannot reach any meaningful event
                }

                // Advance to wall and bounce vertically
                x += vx * tWall;
                y += vy * tWall;
                vy = -vy;
            }

            return null;
        }

        /// <summary>
        /// Backwards-compatible simple version returning only the intersection point (or null) if on field.
        /// </summary>
        public static Vector2? PredictGoalLineIntersection(BallStatus ball)
        {
            var detailed = PredictGoalLineIntersectionDetailed(ball);
            if (detailed.HasValue)
            {
                return detailed.Value.point;
            }
            return null;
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

        /// <summary>
        /// Fast analytical prediction (no bounces) of when/where the current velocity vector will cross x=0.
        /// Returns (hit, y, time). hit=false if either vx>=0 or y not within field height.
        /// </summary>
        public static (bool hit, float yAtGoal, float time)? PredictDirectGoalImpact(BallStatus ball)
        {
            if (ball.Vx >= 0) return null; // Not moving toward home goal.
            if (ball.Vx == 0) return null; // Avoid div by zero.
            double time = (0 - (double)ball.X) / (double)ball.Vx; // Vx < 0 => time > 0
            if (time <= 0 || time > 30) return null; // Ignore extremely far future
            double yAtGoal = ball.Y + ball.Vy * time;
            if (yAtGoal < 0 || yAtGoal > Constants.FieldHeight) return (false, (float)yAtGoal, (float)time);
            return (true, (float)yAtGoal, (float)time);
        }
    }
}
