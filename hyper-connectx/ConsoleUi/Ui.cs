using BLL;

namespace ConsoleUi;

public static class Ui
{
    public static void DrawBoard(EBoardState[,] board)
    {
        int height = board.GetLength(0);
        int width = board.GetLength(1);

        Console.WriteLine();
        for (int y = height - 1; y >= 0; y--)
        {
            Console.Write("│");
            for (int x = 0; x < width; x++)
            {
                char cell = board[y, x] switch
                {
                    EBoardState.Blue => 'B',
                    EBoardState.Red => 'R',
                    _ => ' '
                };
                Console.Write($"{cell}│");
            }
            Console.WriteLine();
        }
        Console.WriteLine(" " + string.Join(" ", Enumerable.Range(1, width)));
        Console.WriteLine();
    }
}