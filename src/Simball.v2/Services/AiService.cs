using System.Numerics;
using Simball.v2.Models;
using Simball.v2.Utils;

namespace Simball.v2.Services
{
    public class AiService
    {
        public TeamInstructions GetInstructions(GameStatusExtended gameStatus)
        {
            // Main AI logic will be called from here
            return new TeamInstructions
            {
                P1Instructions = GetGoalkeeperInstructions(gameStatus),
                P2Instructions = GetPlayerInstructions(gameStatus, gameStatus.YourStatus.P2Status),
                P3Instructions = GetPlayerInstructions(gameStatus, gameStatus.YourStatus.P3Status),
                P4Instructions = GetPlayerInstructions(gameStatus, gameStatus.YourStatus.P4Status),
            };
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
            if (Geometry.Distance(goalkeeperStatus, ballStatus) < 600)
            {
                instruction.BallTargetX = Constants.FieldWidth / 2;
                instruction.BallTargetY = ballStatus.Y;
                instruction.BallVelocity = 300;
                // Move to the ball to kick it
                instruction.MoveToX = ballStatus.X;
                instruction.MoveToY = ballStatus.Y;
                return instruction;
            }

            // Predict where the ball will cross the goal line.
            var intersectionPoint = Geometry.PredictGoalLineIntersection(ballStatus);

            if (intersectionPoint.HasValue)
            {
                var intersectionY = intersectionPoint.Value.Y;

                // Check if the ball is heading towards the goal.
                if (intersectionY >= Constants.GoalPostTopY && intersectionY <= Constants.GoalPostBottomY)
                {
                    // Threat detected: try to intercept the shot.
                    var interception = Geometry.GetInterception(goalkeeperStatus, ballStatus, 200); // Max speed 200
                    if (interception.HasValue && interception.Value.position.X < 500) // Only intercept close to goal
                    {
                        instruction.MoveToX = (int)interception.Value.position.X;
                        instruction.MoveToY = (int)interception.Value.position.Y;
                        instruction.MoveVelocity = 200;
                        return instruction;
                    }
                    
                    // If interception is not possible, fall back to blocking on the line.
                    instruction.MoveToX = 50; // Position slightly in front of the goal line.
                    instruction.MoveToY = (int)intersectionY;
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

        private PlayerInstructions GetPlayerInstructions(GameStatusExtended gameStatus, PlayerStatus playerStatus)
        {
            // Determine player role and delegate
            if (playerStatus == gameStatus.YourStatus.P2Status || playerStatus == gameStatus.YourStatus.P3Status)
            {
                // For simplicity in this autonomous step, we'll have defenders mark the player with the same number.
                var opponentToMark = playerStatus == gameStatus.YourStatus.P2Status ? gameStatus.OpponentStatus.P2Status : gameStatus.OpponentStatus.P3Status;
                return GetDefenderInstructions(gameStatus, playerStatus, opponentToMark);
            }
            else // Player 4 is the midfielder
            {
                return GetMidfielderInstructions(gameStatus, playerStatus);
            }
        }

        private PlayerInstructions GetDefenderInstructions(GameStatusExtended gameStatus, PlayerStatus defenderStatus, PlayerStatus opponentToMark)
        {
            var instruction = new PlayerInstructions { MoveVelocity = 150 };
            var ballStatus = gameStatus.BallStatus;

            // Try to intercept the ball if it's advantageous
            var interception = Geometry.GetInterception(defenderStatus, ballStatus, 200); // Max speed 200
            if (interception.HasValue)
            {
                instruction.MoveToX = (int)interception.Value.position.X;
                instruction.MoveToY = (int)interception.Value.position.Y;
                instruction.MoveVelocity = 200;

                // If close enough to the interception point, prepare to clear the ball
                if (Geometry.Distance(defenderStatus, ballStatus) < 150)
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

        private PlayerInstructions GetMidfielderInstructions(GameStatusExtended gameStatus, PlayerStatus midfielderStatus)
        {
            var instruction = new PlayerInstructions { MoveVelocity = 180 };
            var ballStatus = gameStatus.BallStatus;
            var midfielderPos = new Vector2(midfielderStatus.X, midfielderStatus.Y);

            // Attempt to intercept the ball
            var interception = Geometry.GetInterception(midfielderStatus, ballStatus, 200); // Max speed 200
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
            if (Geometry.Distance(midfielderStatus, ballStatus) < 150)
            {
                var opponents = new[] { gameStatus.OpponentStatus.P1Status, gameStatus.OpponentStatus.P2Status, gameStatus.OpponentStatus.P3Status, gameStatus.OpponentStatus.P4Status };
                
                // Check for a clear shot on goal, ignoring players behind.
                if (Geometry.IsPathClear(midfielderPos, Constants.AwayGoalCenter, opponents, 300, ignoreBehind: true))
                {
                    instruction.BallTargetX = (int)Constants.AwayGoalCenter.X;
                    instruction.BallTargetY = (int)Constants.AwayGoalCenter.Y;
                    instruction.BallVelocity = 300;
                    return instruction;
                }

                // If no clear shot, find the best pass
                var bestPass = FindBestPass(gameStatus, midfielderStatus);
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
            var teammates = new[] { gameStatus.YourStatus.P2Status, gameStatus.YourStatus.P3Status };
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
