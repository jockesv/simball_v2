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

            // Predict where the ball will cross the goal line.
            var intersectionPoint = Geometry.PredictGoalLineIntersection(ballStatus);

            if (intersectionPoint.HasValue)
            {
                var intersectionY = intersectionPoint.Value.Y;

                // Check if the ball is heading towards the goal.
                if (intersectionY >= Constants.GoalPostTopY && intersectionY <= Constants.GoalPostBottomY)
                {
                    // Threat detected: move to intercept.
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
            float y = ballPosition.Y + (Constants.HomeGoalCenter.Y - ballPosition.Y) * (defaultKeeperX - ballPosition.X) / (Constants.HomeGoalCenter.X - ballPosition.X);

            instruction.MoveToX = defaultKeeperX;
            instruction.MoveToY = (int)Math.Clamp(y, Constants.GoalPostTopY, Constants.GoalPostBottomY);

            return instruction;
        }

        // ...existing code...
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
            var opponentPosition = new Vector2(opponentToMark.X, opponentToMark.Y);

            // Position the defender between the opponent and the goal.
            float markingDistance = 500; // How far from the opponent to stay.
            var directionToGoal = Vector2.Normalize(Constants.HomeGoalCenter - opponentPosition);
            var markingPosition = opponentPosition + directionToGoal * markingDistance;

            instruction.MoveToX = (int)markingPosition.X;
            instruction.MoveToY = (int)markingPosition.Y;

            // Basic interception logic if ball is near
            if (Geometry.Distance(defenderStatus, gameStatus.BallStatus) < 800)
            {
                instruction.MoveToX = gameStatus.BallStatus.X;
                instruction.MoveToY = gameStatus.BallStatus.Y;
                instruction.MoveVelocity = 200;
            }

            return instruction;
        }

        private PlayerInstructions GetMidfielderInstructions(GameStatusExtended gameStatus, PlayerStatus midfielderStatus)
        {
            var instruction = new PlayerInstructions { MoveVelocity = 180 };
            var ballStatus = gameStatus.BallStatus;

            // Midfielder's primary role is to get the ball and create plays.
            // For now, a simple "follow the ball" logic.
            instruction.MoveToX = ballStatus.X;
            instruction.MoveToY = ballStatus.Y;

            // If close to the ball, try to shoot at the opponent's goal.
            if (Geometry.Distance(midfielderStatus, ballStatus) < 150)
            {
                instruction.BallTargetX = (int)Constants.AwayGoalCenter.X;
                instruction.BallTargetY = (int)Constants.AwayGoalCenter.Y;
                instruction.BallVelocity = 300;
            }

            return instruction;
        }
    }
}
