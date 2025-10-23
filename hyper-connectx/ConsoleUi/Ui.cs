using BLL;

namespace ConsoleUi;

public static class Ui
{
    public static void DrawBoard(EBoardState[,] board)
    {
        int h = board.GetLength(0);
        int w = board.GetLength(1);

        Console.WriteLine();
        for (int y = h - 1; y >= 0; y--)
        {
            Console.Write("│");
            for (int x = 0; x < w; x++)
            {
                char c = board[y, x] switch
                {
                    EBoardState.Blue => 'B',
                    EBoardState.Red => 'R',
                    _ => ' '
                };
                Console.Write($"{c}│");
            }
            Console.WriteLine();
        }
        Console.WriteLine(" " + string.Join(" ", Enumerable.Range(1, w)));
        Console.WriteLine();
    }
}