namespace BLL;

/// <summary>
/// Interface for AI players that can make moves in a Connect X game.
/// AI logic must live in BLL only and integrate with existing GameBrain and GameState system.
/// </summary>
public interface IAIPlayer
{
    /// <summary>
    /// Determines the best column for the AI to play in the current game state.
    /// </summary>
    /// <param name="gameBrain">The current game state and configuration</param>
    /// <returns>
    /// Best move decision for the player who is to move (<see cref="GameBrain.NextMoveByBlue"/>).
    /// </returns>
    AiMoveDecision DecideMove(GameBrain gameBrain);
}

/// <summary>
/// DTO returned by AI implementations. Keeps ConsoleApp orchestration as a black box consumer,
/// while allowing optional diagnostics (search stats, score).
/// </summary>
public sealed record AiMoveDecision(
    int Column,
    int Score = 0,
    int DepthSearched = 0,
    int NodesEvaluated = 0,
    int Cutoffs = 0
)
{
    public static AiMoveDecision NoMove => new(Column: -1);
}