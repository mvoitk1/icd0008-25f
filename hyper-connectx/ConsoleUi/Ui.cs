using BLL;

namespace ConsoleUi;

public static class Ui
{
    public static void DrawBoard(EBoardState[,] board)
    {
        int height = board.GetLength(0);
        int width = board.GetLength(1);

        Console.SetCursorPosition(0, 0); 
        Console.WriteLine();

        for (int y = height - 1; y >= 0; y--)
        {
            Console.Write("│");
            for (int x = 0; x < width; x++)
            {
                var cell = board[y, x];
                switch (cell)
                {
                    case EBoardState.Blue:
                        Console.ForegroundColor = ConsoleColor.Blue;
                        Console.Write("S");
                        break;
                    case EBoardState.Red:
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.Write("P");
                        break;
                    default:
                        Console.ResetColor();
                        Console.Write(" ");
                        break;
                }

                Console.ResetColor();
                Console.Write("│");
            }

            Console.WriteLine();
        }

        Console.ResetColor();
        Console.Write(" ");
        for (int i = 1; i <= width; i++)
            Console.Write($"{i} ");

        Console.WriteLine("\n");
    }
    
    public static void AnimateWin(EBoardState[,] board, List<(int x, int y)> winningCells)
    {
        for (int blink = 0; blink < 10; blink++)
        {
            Console.Clear();

            int height = board.GetLength(0);
            int width = board.GetLength(1);

            for (int y = height - 1; y >= 0; y--)
            {
                Console.Write("│");
                for (int x = 0; x < width; x++)
                {
                    bool isWinningCell = winningCells.Any(c => c.x == x && c.y == y);
                    var cell = board[y, x];

                    if (isWinningCell && blink % 2 == 0)
                    {
                        Console.ForegroundColor = ConsoleColor.White;
                        Console.Write("*");
                    }
                    else
                    {
                        switch (cell)
                        {
                            case EBoardState.Blue:
                                Console.ForegroundColor = ConsoleColor.Blue;
                                Console.Write("S");
                                break;
                            case EBoardState.Red:
                                Console.ForegroundColor = ConsoleColor.Red;
                                Console.Write("P");
                                break;
                            default:
                                Console.ResetColor();
                                Console.Write(" ");
                                break;
                        }
                    }

                    Console.ResetColor();
                    Console.Write("│");
                }
                Console.WriteLine();
            }

            Console.ResetColor();
            Console.Write(" ");
            for (int i = 1; i <= width; i++)
                Console.Write($"{i} ");
            Console.WriteLine();

            Thread.Sleep(300);
        }
    }
}