using System.Numerics;
using Simball.v2.Models;
using Simball.v2.Utils;
using System.Linq;

namespace Simball.v2.Services
{
    public class AiService
    {
        public TeamInstructions GetInstructions(GameStatusExtended gameStatus)
        {
            var yourPlayers = new[] { gameStatus.YourStatus.P2Status, gameStatus.YourStatus.P3Status, gameStatus.YourStatus.P4Status };
            var ballPos = new Vector2(gameStatus.BallStatus.X, gameStatus.BallStatus.Y);

            // Find the player closest to the ball to be the attacker.
            PlayerStatus? attacker = null;
            double closestDistance = double.MaxValue;

            foreach (var player in yourPlayers)
            {
                var playerPos = new Vector2(player.X, player.Y);
                var distance = Vector2.Distance(playerPos, ballPos);
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    attacker = player;
                }
            }

            var instructions = new TeamInstructions
            {
                P1Instructions = GetGoalkeeperInstructions(gameStatus)
            };

            if (attacker == null)
            {
                // Should not happen, but as a fallback, do nothing.
                instructions.P2Instructions = new PlayerInstructions();
                instructions.P3Instructions = new PlayerInstructions();
                instructions.P4Instructions = new PlayerInstructions();
                return instructions;
            }

            var playerInstructions = new Dictionary<PlayerStatus, PlayerInstructions>();
            var opponents = new List<PlayerStatus> { gameStatus.OpponentStatus.P2Status, gameStatus.OpponentStatus.P3Status, gameStatus.OpponentStatus.P4Status };
            var markedOpponents = new HashSet<PlayerStatus>();

            // Assign Attacker role
            playerInstructions[attacker] = GetAttackerInstructions(gameStatus, attacker);

            // Assign Supporter roles
            foreach (var player in yourPlayers.Where(p => p != attacker))
            {
                PlayerStatus? opponentToMark = null;
                double minOpponentDist = double.MaxValue;

                foreach (var opponent in opponents.Where(o => !markedOpponents.Contains(o)))
                {
                    var dist = Vector2.Distance(new Vector2(player.X, player.Y), new Vector2(opponent.X, opponent.Y));
                    if (dist < minOpponentDist)
                    {
                        minOpponentDist = dist;
                        opponentToMark = opponent;
                    }
                }
                
                if (opponentToMark != null)
                {
                    playerInstructions[player] = GetSupporterInstructions(gameStatus, player, opponentToMark);
                    markedOpponents.Add(opponentToMark);
                }
                else
                {
                    // Fallback: if all opponents are marked, mark the closest one anyway
                    var closestOpponent = opponents.OrderBy(o => Vector2.Distance(new Vector2(player.X, player.Y), new Vector2(o.X, o.Y))).FirstOrDefault();
                    if (closestOpponent != null)
                    {
                        playerInstructions[player] = GetSupporterInstructions(gameStatus, player, closestOpponent);
                    }
                    else
                    {
                        // No opponents to mark, do nothing
                        playerInstructions[player] = new PlayerInstructions();
                    }
                }
            }

            instructions.P2Instructions = playerInstructions.GetValueOrDefault(gameStatus.YourStatus.P2Status, new PlayerInstructions());
            instructions.P3Instructions = playerInstructions.GetValueOrDefault(gameStatus.YourStatus.P3Status, new PlayerInstructions());
            instructions.P4Instructions = playerInstructions.GetValueOrDefault(gameStatus.YourStatus.P4Status, new PlayerInstructions());

            return instructions;
        }

        private PlayerInstructions GetGoalkeeperInstructions(GameStatusExtended gameStatus)
        {
            var ballStatus = gameStatus.BallStatus;
            var goalkeeperStatus = gameStatus.YourStatus.P1Status;

            var instruction = new PlayerInstructions
            {
                MoveVelocity = 200 // Default speed
            };

            // Aggressive clearing logic
            if (Geometry.Distance(goalkeeperStatus, ballStatus) < 800)
            {
                instruction.BallTargetX = Constants.FieldWidth / 2;
                instruction.BallTargetY = ballStatus.Y;
                instruction.BallVelocity = 300;
                // Move to the ball to kick it
                instruction.MoveToX = ballStatus.X;
                instruction.MoveToY = ballStatus.Y;
                return instruction;
            }

            // Use detailed prediction including time to impact
            var detailed = Geometry.PredictGoalLineIntersectionDetailed(ballStatus);
            if (detailed.HasValue)
            {
                var (onTarget, point, timeToImpact) = detailed.Value;
                var intersectionY = point.Y;

                // If shot is on target, prioritize covering that y with anticipation.
                if (onTarget)
                {
                    // Compute how far keeper can move vertically in available time (assuming 200 speed ~ units/sec)
                    // If speed unit mismatch exists, this can be tuned.
                    float keeperSpeed = 200f;
                    var currentKeeperPos = new Vector2(goalkeeperStatus.X, goalkeeperStatus.Y);
                    float maxMoveDist = keeperSpeed * (float)timeToImpact;
                    float desiredY = Math.Clamp(intersectionY, Constants.GoalPostTopY, Constants.GoalPostBottomY);

                    // Smoothly move toward desired line position
                    if (Math.Abs(desiredY - currentKeeperPos.Y) > maxMoveDist)
                    {
                        desiredY = currentKeeperPos.Y + MathF.Sign(desiredY - currentKeeperPos.Y) * maxMoveDist;
                    }

                    // If ball is very close in X, stay closer to line; else hold a forward position for angle reduction.
                    int forwardX = ballStatus.X < 2000 ? 120 : 260; // dynamic depth
                    instruction.MoveToX = forwardX;
                    instruction.MoveToY = (int)desiredY;
                    instruction.MoveVelocity = 200;

                    // Late emergency: if time < 0.4s and we're off by a lot, snap to line center of target
                    if (timeToImpact < 0.4)
                    {
                        instruction.MoveToX = 80;
                        instruction.MoveToY = (int)desiredY;
                    }
                    return instruction;
                }
                else
                {
                    // Not on target but approaching: position mid-goal, bias toward projected y to be ready for deflection.
                    float clamped = Math.Clamp(intersectionY, Constants.GoalPostTopY, Constants.GoalPostBottomY);
                    instruction.MoveToX = 260;
                    instruction.MoveToY = (int)clamped;
                    return instruction;
                }
            }

            // No immediate threat: adopt a default defensive position.
            // Position on the line between the ball and the center of the goal.
            var ballPosition = new Vector2(ballStatus.X, ballStatus.Y);
            
            // Place the keeper a bit out from the goal line.
            const int defaultKeeperX = 300;
            
            // Calculate the y-position on the line from the ball to the goal center.
            float y;
            float dx = Constants.HomeGoalCenter.X - ballPosition.X;
            if (Math.Abs(dx) < 1e-6)
            {
                y = Constants.HomeGoalCenter.Y;
            }
            else
            {
                y = ballPosition.Y + (Constants.HomeGoalCenter.Y - ballPosition.Y) * (defaultKeeperX - ballPosition.X) / dx;
            }

            instruction.MoveToX = defaultKeeperX;
            instruction.MoveToY = (int)Math.Clamp(y, Constants.GoalPostTopY, Constants.GoalPostBottomY);

            return instruction;
        }

        private PlayerInstructions GetSupporterInstructions(GameStatusExtended gameStatus, PlayerStatus supporterStatus, PlayerStatus opponentToMark)
        {
            var instruction = new PlayerInstructions { MoveVelocity = 150 };
            var ballStatus = gameStatus.BallStatus;

            // Try to intercept the ball if it's advantageous
            var interception = Geometry.GetInterception(supporterStatus, ballStatus, 200); // Max speed 200
            if (interception.HasValue)
            {
                instruction.MoveToX = (int)interception.Value.position.X;
                instruction.MoveToY = (int)interception.Value.position.Y;
                instruction.MoveVelocity = 200;

                // If close enough to the interception point, prepare to clear the ball
                if (Geometry.Distance(supporterStatus, ballStatus) < 150)
                {
                    // Always clear towards the opponent's side.
                    instruction.BallTargetX = Constants.FieldWidth;
                    // Aim for the corner that is further away from the ball's current Y position.
                    instruction.BallTargetY = ballStatus.Y > Constants.FieldHeight / 2 ? 0 : Constants.FieldHeight;
                    instruction.BallVelocity = 250; // A strong kick to clear the zone
                }
                return instruction;
            }

            // Fallback to marking an opponent if no interception is viable
            var opponentPosition = new Vector2(opponentToMark.X, opponentToMark.Y);
            float markingDistance = 500; // How far from the opponent to stay.
            var directionToGoal = Vector2.Normalize(Constants.HomeGoalCenter - opponentPosition);
            var markingPosition = opponentPosition + directionToGoal * markingDistance;

            instruction.MoveToX = (int)markingPosition.X;
            instruction.MoveToY = (int)markingPosition.Y;

            return instruction;
        }

        private PlayerInstructions GetAttackerInstructions(GameStatusExtended gameStatus, PlayerStatus attackerStatus)
        {
            var instruction = new PlayerInstructions { MoveVelocity = 180 };
            var ballStatus = gameStatus.BallStatus;
            var attackerPos = new Vector2(attackerStatus.X, attackerStatus.Y);

            // Attempt to intercept the ball
            var interception = Geometry.GetInterception(attackerStatus, ballStatus, 200); // Max speed 200
            if (interception.HasValue)
            {
                instruction.MoveToX = (int)interception.Value.position.X;
                instruction.MoveToY = (int)interception.Value.position.Y;
                instruction.MoveVelocity = 200;
            }
            else
            {
                // If interception is not possible, move to a strategic position based on ball location
                instruction.MoveToX = ballStatus.X;
                instruction.MoveToY = ballStatus.Y;
            }

            // If close to the ball, decide whether to shoot or pass.
            if (Geometry.Distance(attackerStatus, ballStatus) < 150)
            {
                var opponents = new[] { gameStatus.OpponentStatus.P1Status, gameStatus.OpponentStatus.P2Status, gameStatus.OpponentStatus.P3Status, gameStatus.OpponentStatus.P4Status };
                
                // Check for a clear shot on goal, ignoring players behind.
                if (Geometry.IsPathClear(attackerPos, Constants.AwayGoalCenter, opponents, 300, ignoreBehind: true))
                {
                    instruction.BallTargetX = (int)Constants.AwayGoalCenter.X;
                    instruction.BallTargetY = (int)Constants.AwayGoalCenter.Y;
                    instruction.BallVelocity = 300;
                    return instruction;
                }

                // If no clear shot, find the best pass
                var bestPass = FindBestPass(gameStatus, attackerStatus);
                if (bestPass.HasValue)
                {
                    instruction.BallTargetX = (int)bestPass.Value.target.X;
                    instruction.BallTargetY = (int)bestPass.Value.target.Y;
                    instruction.BallVelocity = 200;
                    return instruction;
                }

                // Default to shooting if no other option
                instruction.BallTargetX = (int)Constants.AwayGoalCenter.X;
                instruction.BallTargetY = (int)Constants.AwayGoalCenter.Y;
                instruction.BallVelocity = 300;
            }

            return instruction;
        }

        private (Vector2 target, double score)? FindBestPass(GameStatusExtended gameStatus, PlayerStatus player)
        {
            var playerPos = new Vector2(player.X, player.Y);
            var teammates = new[] { gameStatus.YourStatus.P2Status, gameStatus.YourStatus.P3Status, gameStatus.YourStatus.P4Status }.Where(p => p != player);
            var opponents = new[] { gameStatus.OpponentStatus.P1Status, gameStatus.OpponentStatus.P2Status, gameStatus.OpponentStatus.P3Status, gameStatus.OpponentStatus.P4Status };

            (Vector2 target, double score)? bestPass = null;

            foreach (var teammate in teammates)
            {
                var teammatePos = new Vector2(teammate.X, teammate.Y);

                // 180-degree rule: can't pass backward
                if (teammatePos.X < playerPos.X)
                {
                    continue;
                }

                if (Geometry.IsPathClear(playerPos, teammatePos, opponents, 300))
                {
                    // Score the pass based on how far it advances the ball
                    double score = teammatePos.X - playerPos.X;
                    if (!bestPass.HasValue || score > bestPass.Value.score)
                    {
                        bestPass = (teammatePos, score);
                    }
                }
            }
            return bestPass;
        }
    }
}
