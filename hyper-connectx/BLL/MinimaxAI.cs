namespace BLL;

/// <summary>
/// Deterministic AI using minimax with alpha-beta pruning.
/// - AI always plays for the side to move in the provided <see cref="GameBrain"/>.
/// - Never mutates the live game state (uses <see cref="GameBrain.CloneForSimulation"/>).
/// </summary>
public sealed class MinimaxAI : IAIPlayer
{
    private readonly int _maxDepth;

    public MinimaxAI(int maxDepth = 5)
    {
        if (maxDepth < 1) throw new ArgumentOutOfRangeException(nameof(maxDepth), "Depth must be >= 1");
        _maxDepth = maxDepth;
    }

    public AiMoveDecision DecideMove(GameBrain gameBrain)
    {
        var rootMoves = GetOrderedValidMoves(gameBrain);
        if (rootMoves.Count == 0) return AiMoveDecision.NoMove;
        if (rootMoves.Count == 1) return new AiMoveDecision(Column: rootMoves[0], DepthSearched: 1);

        var aiSide = gameBrain.NextMoveByBlue ? EBoardState.Blue : EBoardState.Red;

        // Immediate win check (fast-path, deterministic: ordered moves)
        foreach (var col in rootMoves)
        {
            var sim = gameBrain.CloneForSimulation();
            sim.MakeMove(col);
            if (sim.CheckWin() != null)
            {
                return new AiMoveDecision(
                    Column: col,
                    Score: 100000,
                    DepthSearched: 1,
                    NodesEvaluated: 1
                );
            }
        }

        int bestCol = rootMoves[0];
        int bestScore = int.MinValue;

        var nodes = 0;
        var cutoffs = 0;

        // Depth includes root ply; remaining depth for recursion is _maxDepth-1
        foreach (var col in rootMoves)
        {
            var sim = gameBrain.CloneForSimulation();
            sim.MakeMove(col);

            int score = Search(sim, depthRemaining: _maxDepth - 1, alpha: int.MinValue, beta: int.MaxValue, aiSide, ref nodes, ref cutoffs);

            if (score > bestScore)
            {
                bestScore = score;
                bestCol = col;
            }
        }

        return new AiMoveDecision(
            Column: bestCol,
            Score: bestScore,
            DepthSearched: _maxDepth,
            NodesEvaluated: nodes,
            Cutoffs: cutoffs
        );
    }

    private int Search(GameBrain gameBrain, int depthRemaining, int alpha, int beta, EBoardState aiSide, ref int nodes, ref int cutoffs)
    {
        // Terminal: previous move won?
        var win = gameBrain.CheckWin();
        if (win != null)
        {
            // gameBrain.NextMoveByBlue is already toggled after last move.
            // Winner is the opposite of side-to-move.
            var winner = gameBrain.NextMoveByBlue ? EBoardState.Red : EBoardState.Blue;

            // Prefer faster wins / slower losses using depthRemaining.
            return winner == aiSide
                ? 100000 + depthRemaining
                : -100000 - depthRemaining;
        }

        if (gameBrain.IsBoardFull())
        {
            return 0;
        }

        if (depthRemaining <= 0)
        {
            nodes++;
            return Evaluate(gameBrain, aiSide);
        }

        var moves = GetOrderedValidMoves(gameBrain);
        if (moves.Count == 0)
        {
            return 0;
        }

        bool maximizing = (gameBrain.NextMoveByBlue ? EBoardState.Blue : EBoardState.Red) == aiSide;

        if (maximizing)
        {
            int value = int.MinValue;

            foreach (var col in moves)
            {
                var sim = gameBrain.CloneForSimulation();
                sim.MakeMove(col);

                int score = Search(sim, depthRemaining - 1, alpha, beta, aiSide, ref nodes, ref cutoffs);
                if (score > value) value = score;

                if (value > alpha) alpha = value;
                if (beta <= alpha)
                {
                    cutoffs++;
                    break;
                }
            }

            return value;
        }
        else
        {
            int value = int.MaxValue;

            foreach (var col in moves)
            {
                var sim = gameBrain.CloneForSimulation();
                sim.MakeMove(col);

                int score = Search(sim, depthRemaining - 1, alpha, beta, aiSide, ref nodes, ref cutoffs);
                if (score < value) value = score;

                if (value < beta) beta = value;
                if (beta <= alpha)
                {
                    cutoffs++;
                    break;
                }
            }

            return value;
        }
    }

    private static List<int> GetOrderedValidMoves(GameBrain gameBrain)
    {
        // Deterministic ordering: center-first, then expanding outward.
        var config = gameBrain.GameConfiguration;
        var board = gameBrain.GetBoard();

        var valid = new List<int>(capacity: config.BoardWidth);
        for (int x = 0; x < config.BoardWidth; x++)
        {
            if (board[config.BoardHeight - 1, x] == EBoardState.Empty)
                valid.Add(x);
        }

        int center = config.BoardWidth / 2;
        valid.Sort((a, b) =>
        {
            int da = Math.Abs(a - center);
            int db = Math.Abs(b - center);
            if (da != db) return da.CompareTo(db);
            return a.CompareTo(b);
        });

        return valid;
    }

    private static int Evaluate(GameBrain gameBrain, EBoardState aiSide)
    {
        // Simple heuristic:
        // - Center preference
        // - Potential line segments where opponent not present
        var board = gameBrain.GetBoard();
        var cfg = gameBrain.GameConfiguration;

        var opp = aiSide == EBoardState.Blue ? EBoardState.Red : EBoardState.Blue;

        int score = 0;

        // Center column preference
        int centerCol = cfg.BoardWidth / 2;
        for (int y = 0; y < cfg.BoardHeight; y++)
        {
            if (board[y, centerCol] == aiSide) score += 3;
            else if (board[y, centerCol] == opp) score -= 3;
        }

        score += EvaluatePotential(board, cfg, aiSide) * 10;
        score -= EvaluatePotential(board, cfg, opp) * 10;

        return score;
    }

    private static int EvaluatePotential(EBoardState[,] board, GameConfiguration cfg, EBoardState side)
    {
        // Count segments of length K that contain only (side + empty),
        // weighting by number of side pieces in the segment.
        int total = 0;

        var directions = new (int dx, int dy)[] { (1, 0), (0, 1), (1, 1), (1, -1) };

        for (int y = 0; y < cfg.BoardHeight; y++)
        for (int x = 0; x < cfg.BoardWidth; x++)
        {
            foreach (var (dx, dy) in directions)
            {
                int sideCount = 0;
                int emptyCount = 0;
                bool valid = true;

                for (int i = 0; i < cfg.WinCondition; i++)
                {
                    int nx = x + dx * i;
                    int ny = y + dy * i;

                    if (cfg.WrapAround)
                        nx = (nx + cfg.BoardWidth) % cfg.BoardWidth;
                    else if (nx < 0 || nx >= cfg.BoardWidth)
                    {
                        valid = false;
                        break;
                    }

                    if (ny < 0 || ny >= cfg.BoardHeight)
                    {
                        valid = false;
                        break;
                    }

                    var cell = board[ny, nx];
                    if (cell == side) sideCount++;
                    else if (cell == EBoardState.Empty) emptyCount++;
                    else
                    {
                        valid = false;
                        break;
                    }
                }

                if (!valid) continue;
                if (sideCount == 0 || emptyCount == 0) continue;

                // Reward closer-to-complete segments
                total += sideCount * sideCount;
            }
        }

        return total;
    }
}