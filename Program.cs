using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace ConsoleTetris
{
    public class Tetromino
    {
        public int[,] Shape { get; private set; }
        public int X { get; set; }
        public int Y { get; set; }
        public ConsoleColor Color { get; }
        public string Name { get; }

        public Tetromino(int[,] shape, ConsoleColor color, string name)
        {
            Shape = shape;
            Color = color;
            Name = name;
        }

        public void Rotate()
        {
            Shape = GetRotatedShape();
        }

        public int[,] GetRotatedShape()
        {
            int rows = Shape.GetLength(0);
            int cols = Shape.GetLength(1);
            int[,] rotated = new int[cols, rows];

            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    rotated[x, rows - 1 - y] = Shape[y, x];
                }
            }

            return rotated;
        }

        public Tetromino Clone()
        {
            return new Tetromino((int[,])Shape.Clone(), Color, Name)
            {
                X = X,
                Y = Y
            };
        }
    }

    public class GameField
    {
        public int Width { get; }
        public int Height { get; }

        private readonly int[,] grid;
        private readonly ConsoleColor?[,] colorGrid;

        private readonly char[,] chars;
        private readonly ConsoleColor[,] fg;
        private readonly ConsoleColor[,] bg;
        private readonly StringBuilder frameBuilder;
        private string lastFrame = string.Empty;

        private readonly int totalWidth;
        private readonly int totalHeight;
        private readonly int fieldTop = 3;
        private readonly int fieldLeft = 0;
        private readonly int sideX;

        public GameField(int width, int height)
        {
            Width = width;
            Height = height;

            grid = new int[height, width];
            colorGrid = new ConsoleColor?[height, width];

            totalWidth = 70;
            totalHeight = height + 12;
            sideX = width * 2 + 6;

            chars = new char[totalHeight, totalWidth];
            fg = new ConsoleColor[totalHeight, totalWidth];
            bg = new ConsoleColor[totalHeight, totalWidth];
            frameBuilder = new StringBuilder(totalHeight * (totalWidth + 8));
        }

        public bool IsValidPosition(Tetromino piece, int newX, int newY, int[,] testShape = null)
        {
            int[,] shape = testShape ?? piece.Shape;

            for (int y = 0; y < shape.GetLength(0); y++)
            {
                for (int x = 0; x < shape.GetLength(1); x++)
                {
                    if (shape[y, x] == 0)
                    {
                        continue;
                    }

                    int fieldX = newX + x;
                    int fieldY = newY + y;

                    if (fieldX < 0 || fieldX >= Width || fieldY < 0 || fieldY >= Height)
                    {
                        return false;
                    }

                    if (grid[fieldY, fieldX] == 1)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public void Merge(Tetromino piece)
        {
            for (int y = 0; y < piece.Shape.GetLength(0); y++)
            {
                for (int x = 0; x < piece.Shape.GetLength(1); x++)
                {
                    if (piece.Shape[y, x] == 1)
                    {
                        int py = piece.Y + y;
                        int px = piece.X + x;
                        grid[py, px] = 1;
                        colorGrid[py, px] = piece.Color;
                    }
                }
            }
        }

        public int ClearLines()
        {
            int cleared = 0;

            for (int y = Height - 1; y >= 0; y--)
            {
                bool full = true;

                for (int x = 0; x < Width; x++)
                {
                    if (grid[y, x] == 0)
                    {
                        full = false;
                        break;
                    }
                }

                if (!full)
                {
                    continue;
                }

                for (int row = y; row > 0; row--)
                {
                    for (int col = 0; col < Width; col++)
                    {
                        grid[row, col] = grid[row - 1, col];
                        colorGrid[row, col] = colorGrid[row - 1, col];
                    }
                }

                for (int col = 0; col < Width; col++)
                {
                    grid[0, col] = 0;
                    colorGrid[0, col] = null;
                }

                cleared++;
                y++;
            }

            return cleared;
        }

        public bool IsGameOver()
        {
            for (int x = 0; x < Width; x++)
            {
                if (grid[0, x] == 1)
                {
                    return true;
                }
            }

            return false;
        }

        public int GetGhostY(Tetromino piece)
        {
            int ghostY = piece.Y;

            while (IsValidPosition(piece, piece.X, ghostY + 1))
            {
                ghostY++;
            }

            return ghostY;
        }

        public void Draw(
            Tetromino currentPiece,
            Tetromino nextPiece,
            Tetromino holdPiece,
            int score,
            int level,
            int bestScore,
            bool holdUsedThisTurn,
            bool gameOver,
            bool paused)
        {
            ClearBuffers();

            DrawText(0, 0, "╔════════════════════ TETRIS PRO ════════════════════╗", ConsoleColor.Cyan);
            DrawText(0, 1, $"  Счёт: {score,-8}Рекорд: {bestScore,-6}Уровень: {level,-3}", ConsoleColor.White);

            DrawBorder();
            DrawBoard(currentPiece);
            DrawSidePanel(nextPiece, holdPiece, holdUsedThisTurn, score, gameOver, paused);
            DrawControls();

            string frame = BuildFrame();

            if (frame == lastFrame)
            {
                return;
            }

            Console.SetCursorPosition(0, 0);
            Console.Write(frame);
            lastFrame = frame;
        }

        private void ClearBuffers()
        {
            for (int y = 0; y < totalHeight; y++)
            {
                for (int x = 0; x < totalWidth; x++)
                {
                    chars[y, x] = ' ';
                    fg[y, x] = ConsoleColor.White;
                    bg[y, x] = ConsoleColor.Black;
                }
            }
        }

        private void DrawBorder()
        {
            int innerWidth = Width * 2;
            int bottomY = fieldTop + Height + 1;

            SetCell(fieldLeft, fieldTop, '╔', ConsoleColor.DarkCyan);
            SetCell(fieldLeft + innerWidth + 1, fieldTop, '╗', ConsoleColor.DarkCyan);

            for (int i = 0; i < innerWidth; i++)
            {
                SetCell(fieldLeft + 1 + i, fieldTop, '═', ConsoleColor.DarkCyan);
            }

            for (int y = 0; y < Height; y++)
            {
                int sy = fieldTop + 1 + y;
                SetCell(fieldLeft, sy, '║', ConsoleColor.DarkCyan);
                SetCell(fieldLeft + innerWidth + 1, sy, '║', ConsoleColor.DarkCyan);
            }

            SetCell(fieldLeft, bottomY, '╚', ConsoleColor.DarkCyan);
            SetCell(fieldLeft + innerWidth + 1, bottomY, '╝', ConsoleColor.DarkCyan);

            for (int i = 0; i < innerWidth; i++)
            {
                SetCell(fieldLeft + 1 + i, bottomY, '═', ConsoleColor.DarkCyan);
            }
        }

        private void DrawBoard(Tetromino currentPiece)
        {
            int ghostY = currentPiece != null ? GetGhostY(currentPiece) : -1;

            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    int sx = fieldLeft + 1 + x * 2;
                    int sy = fieldTop + 1 + y;

                    bool isCurrentCell = currentPiece != null &&
                        IsPieceCell(currentPiece, currentPiece.X, currentPiece.Y, x, y);

                    bool isGhostCell = currentPiece != null &&
                        ghostY != currentPiece.Y &&
                        !isCurrentCell &&
                        IsPieceCell(currentPiece, currentPiece.X, ghostY, x, y);

                    if (isCurrentCell)
                    {
                        SetDoubleCell(sx, sy, '█', '█', currentPiece.Color, ConsoleColor.Black);
                        continue;
                    }

                    if (isGhostCell)
                    {
                        SetDoubleCell(sx, sy, '░', '░', ConsoleColor.DarkGray, ConsoleColor.Black);
                        continue;
                    }

                    if (grid[y, x] == 1)
                    {
                        SetDoubleCell(sx, sy, '█', '█', colorGrid[y, x] ?? ConsoleColor.Gray, ConsoleColor.Black);
                    }
                    else
                    {
                        SetDoubleCell(sx, sy, ' ', ' ', ConsoleColor.White, ConsoleColor.Black);
                    }
                }
            }
        }

        private void DrawSidePanel(
            Tetromino nextPiece,
            Tetromino holdPiece,
            bool holdUsedThisTurn,
            int score,
            bool gameOver,
            bool paused)
        {
            DrawText(sideX, 3, "СЛЕДУЮЩАЯ", ConsoleColor.Cyan);
            DrawMiniPiece(nextPiece, sideX, 4);

            DrawText(sideX, 9, "ЗАПАС", ConsoleColor.Cyan);
            DrawMiniPiece(holdPiece, sideX, 10);

            DrawText(
                sideX,
                15,
                holdUsedThisTurn ? "Запас уже использован" : "Запас готов",
                holdUsedThisTurn ? ConsoleColor.DarkGray : ConsoleColor.Green);

            if (paused)
            {
                DrawText(sideX, 17, "ПАУЗА", ConsoleColor.Yellow);
            }

            if (gameOver)
            {
                DrawText(sideX, 17, "ИГРА ОКОНЧЕНА", ConsoleColor.Red);
                DrawText(sideX, 18, $"Счёт: {score}", ConsoleColor.White);
                DrawText(sideX, 19, "R   - заново", ConsoleColor.White);
                DrawText(sideX, 20, "Esc - выход", ConsoleColor.White);
            }
        }

        private void DrawControls()
        {
            DrawText(sideX, 22, "Управление", ConsoleColor.Cyan);
            DrawText(sideX, 23, "Влево/Вправо - ход", ConsoleColor.White);
            DrawText(sideX, 24, "Вверх/Пробел - поворот", ConsoleColor.White);
            DrawText(sideX, 25, "Вниз         - ускорить", ConsoleColor.White);
            DrawText(sideX, 26, "Enter        - сброс", ConsoleColor.White);
            DrawText(sideX, 27, "C            - запас", ConsoleColor.White);
            DrawText(sideX, 28, "P            - пауза", ConsoleColor.White);
            DrawText(sideX, 29, "Esc          - выход", ConsoleColor.White);
        }

        private void DrawMiniPiece(Tetromino piece, int x, int y)
        {
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 8; col++)
                {
                    SetCell(x + col, y + row, ' ', ConsoleColor.White, ConsoleColor.Black);
                }
            }

            if (piece == null)
            {
                return;
            }

            for (int py = 0; py < piece.Shape.GetLength(0); py++)
            {
                for (int px = 0; px < piece.Shape.GetLength(1); px++)
                {
                    if (piece.Shape[py, px] == 0)
                    {
                        continue;
                    }

                    int sx = x + px * 2;
                    int sy = y + py;
                    SetDoubleCell(sx, sy, '█', '█', piece.Color, ConsoleColor.Black);
                }
            }
        }

        private static bool IsPieceCell(Tetromino piece, int offsetX, int offsetY, int x, int y)
        {
            for (int py = 0; py < piece.Shape.GetLength(0); py++)
            {
                for (int px = 0; px < piece.Shape.GetLength(1); px++)
                {
                    if (piece.Shape[py, px] == 1 &&
                        offsetX + px == x &&
                        offsetY + py == y)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void DrawText(int x, int y, string text, ConsoleColor color)
        {
            if (y < 0 || y >= totalHeight)
            {
                return;
            }

            for (int i = 0; i < text.Length && x + i < totalWidth; i++)
            {
                if (x + i >= 0)
                {
                    SetCell(x + i, y, text[i], color, ConsoleColor.Black);
                }
            }
        }

        private void SetDoubleCell(int x, int y, char left, char right, ConsoleColor foreground, ConsoleColor background)
        {
            SetCell(x, y, left, foreground, background);
            SetCell(x + 1, y, right, foreground, background);
        }

        private void SetCell(int x, int y, char c, ConsoleColor foreground)
        {
            SetCell(x, y, c, foreground, ConsoleColor.Black);
        }

        private void SetCell(int x, int y, char c, ConsoleColor foreground, ConsoleColor background)
        {
            if (x < 0 || x >= totalWidth || y < 0 || y >= totalHeight)
            {
                return;
            }

            chars[y, x] = c;
            fg[y, x] = foreground;
            bg[y, x] = background;
        }

        private string BuildFrame()
        {
            frameBuilder.Clear();

            ConsoleColor currentFg = fg[0, 0];
            ConsoleColor currentBg = bg[0, 0];

            AppendColor(currentFg, currentBg);

            for (int y = 0; y < totalHeight; y++)
            {
                for (int x = 0; x < totalWidth; x++)
                {
                    if (fg[y, x] != currentFg || bg[y, x] != currentBg)
                    {
                        currentFg = fg[y, x];
                        currentBg = bg[y, x];
                        AppendColor(currentFg, currentBg);
                    }

                    frameBuilder.Append(chars[y, x]);
                }

                if (y < totalHeight - 1)
                {
                    frameBuilder.Append('\n');
                }
            }

            frameBuilder.Append("\x1b[0m");
            return frameBuilder.ToString();
        }

        private void AppendColor(ConsoleColor foreground, ConsoleColor background)
        {
            frameBuilder.Append("\x1b[0m");
            frameBuilder.Append($"\x1b[{ToAnsiForeground(foreground)}m");
            frameBuilder.Append($"\x1b[{ToAnsiBackground(background)}m");
        }

        private static int ToAnsiForeground(ConsoleColor color)
        {
            return color switch
            {
                ConsoleColor.Black => 30,
                ConsoleColor.DarkRed => 31,
                ConsoleColor.DarkGreen => 32,
                ConsoleColor.DarkYellow => 33,
                ConsoleColor.DarkBlue => 34,
                ConsoleColor.DarkMagenta => 35,
                ConsoleColor.DarkCyan => 36,
                ConsoleColor.Gray => 37,
                ConsoleColor.DarkGray => 90,
                ConsoleColor.Red => 91,
                ConsoleColor.Green => 92,
                ConsoleColor.Yellow => 93,
                ConsoleColor.Blue => 94,
                ConsoleColor.Magenta => 95,
                ConsoleColor.Cyan => 96,
                ConsoleColor.White => 97,
                _ => 37
            };
        }

        private static int ToAnsiBackground(ConsoleColor color)
        {
            return color switch
            {
                ConsoleColor.Black => 40,
                ConsoleColor.DarkRed => 41,
                ConsoleColor.DarkGreen => 42,
                ConsoleColor.DarkYellow => 43,
                ConsoleColor.DarkBlue => 44,
                ConsoleColor.DarkMagenta => 45,
                ConsoleColor.DarkCyan => 46,
                ConsoleColor.Gray => 47,
                ConsoleColor.DarkGray => 100,
                ConsoleColor.Red => 101,
                ConsoleColor.Green => 102,
                ConsoleColor.Yellow => 103,
                ConsoleColor.Blue => 104,
                ConsoleColor.Magenta => 105,
                ConsoleColor.Cyan => 106,
                ConsoleColor.White => 107,
                _ => 40
            };
        }
    }

    public class TetrisGame
    {
        private readonly int fieldWidth = 10;
        private readonly int fieldHeight = 20;
        private readonly Random random = new Random();

        private GameField field;
        private Tetromino currentPiece;
        private Tetromino nextPiece;
        private Tetromino holdPiece;
        private bool holdUsedThisTurn;
        private bool gameOver;
        private bool paused;
        private int score;
        private int level;
        private int bestScore;

        private readonly List<(int[,] shape, ConsoleColor color, string name)> shapeTemplates =
            new List<(int[,], ConsoleColor, string)>
            {
                (new int[,] { { 1, 1, 1, 1 } }, ConsoleColor.Cyan, "I"),
                (new int[,] { { 1, 1 }, { 1, 1 } }, ConsoleColor.Yellow, "O"),
                (new int[,] { { 0, 1, 0 }, { 1, 1, 1 } }, ConsoleColor.Magenta, "T"),
                (new int[,] { { 1, 0, 0 }, { 1, 1, 1 } }, ConsoleColor.DarkYellow, "L"),
                (new int[,] { { 0, 0, 1 }, { 1, 1, 1 } }, ConsoleColor.Blue, "J"),
                (new int[,] { { 0, 1, 1 }, { 1, 1, 0 } }, ConsoleColor.Green, "S"),
                (new int[,] { { 1, 1, 0 }, { 0, 1, 1 } }, ConsoleColor.Red, "Z")
            };

        public void Run()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.CursorVisible = false;
            Console.Clear();
            Console.Write("\x1b[2J\x1b[H\x1b[?25l");

            try
            {
                Console.SetWindowSize(Math.Max(Console.WindowWidth, 80), Math.Max(Console.WindowHeight, 35));
                Console.SetBufferSize(Math.Max(Console.BufferWidth, 80), Math.Max(Console.BufferHeight, 35));
            }
            catch
            {
            }

            while (true)
            {
                ShowStartMenu();
                StartNewGame();
                GameLoop();

                while (true)
                {
                    field.Draw(currentPiece, nextPiece, holdPiece, score, level, bestScore, holdUsedThisTurn, true, false);

                    ConsoleKey key = Console.ReadKey(true).Key;
                    if (key == ConsoleKey.R)
                    {
                        break;
                    }

                    if (key == ConsoleKey.Escape)
                    {
                        ExitGame();
                        return;
                    }
                }
            }
        }

        private void ShowStartMenu()
        {
            Console.Clear();
            Console.WriteLine("╔══════════════════════════════════════╗");
            Console.WriteLine("║              TETRIS PRO              ║");
            Console.WriteLine("╚══════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine("Управление:");
            Console.WriteLine("  Стрелка влево / вправо - движение");
            Console.WriteLine("  Стрелка вверх / Пробел - поворот");
            Console.WriteLine("  Стрелка вниз          - ускорить падение");
            Console.WriteLine("  Enter                 - мгновенно сбросить");
            Console.WriteLine("  C                     - в запас");
            Console.WriteLine("  P                     - пауза");
            Console.WriteLine("  Esc                   - выход");
            Console.WriteLine();
            Console.WriteLine("Нажмите любую клавишу, чтобы начать...");
            Console.ReadKey(true);
        }

        private void StartNewGame()
        {
            field = new GameField(fieldWidth, fieldHeight);
            score = 0;
            level = 1;
            paused = false;
            gameOver = false;
            holdPiece = null;
            holdUsedThisTurn = false;
            nextPiece = CreateRandomPiece();
            SpawnPiece();
            Console.Clear();
        }

        private Tetromino CreateRandomPiece()
        {
            var template = shapeTemplates[random.Next(shapeTemplates.Count)];
            return new Tetromino((int[,])template.shape.Clone(), template.color, template.name);
        }

        private void SpawnPiece()
        {
            currentPiece = nextPiece ?? CreateRandomPiece();
            nextPiece = CreateRandomPiece();

            currentPiece.X = fieldWidth / 2 - currentPiece.Shape.GetLength(1) / 2;
            currentPiece.Y = 0;
            holdUsedThisTurn = false;

            if (!field.IsValidPosition(currentPiece, currentPiece.X, currentPiece.Y))
            {
                gameOver = true;
            }
        }

        private void GameLoop()
        {
            DateTime lastFall = DateTime.Now;

            while (!gameOver)
            {
                while (Console.KeyAvailable)
                {
                    HandleInput(Console.ReadKey(true).Key);
                }

                if (!paused)
                {
                    int fallDelayMs = Math.Max(80, 500 - (level - 1) * 35);

                    if ((DateTime.Now - lastFall).TotalMilliseconds >= fallDelayMs)
                    {
                        UpdateGame();
                        lastFall = DateTime.Now;
                    }
                }

                field.Draw(currentPiece, nextPiece, holdPiece, score, level, bestScore, holdUsedThisTurn, false, paused);
                Thread.Sleep(16);
            }

            if (score > bestScore)
            {
                bestScore = score;
            }
        }

        private void HandleInput(ConsoleKey key)
        {
            if (currentPiece == null)
            {
                return;
            }

            switch (key)
            {
                case ConsoleKey.P:
                    paused = !paused;
                    break;

                case ConsoleKey.LeftArrow:
                    if (!paused && field.IsValidPosition(currentPiece, currentPiece.X - 1, currentPiece.Y))
                    {
                        currentPiece.X--;
                    }
                    break;

                case ConsoleKey.RightArrow:
                    if (!paused && field.IsValidPosition(currentPiece, currentPiece.X + 1, currentPiece.Y))
                    {
                        currentPiece.X++;
                    }
                    break;

                case ConsoleKey.DownArrow:
                    if (!paused)
                    {
                        if (field.IsValidPosition(currentPiece, currentPiece.X, currentPiece.Y + 1))
                        {
                            currentPiece.Y++;
                            score += 1;
                        }
                        else
                        {
                            LockPiece();
                        }
                    }
                    break;

                case ConsoleKey.UpArrow:
                case ConsoleKey.Spacebar:
                    if (!paused)
                    {
                        int[,] rotated = currentPiece.GetRotatedShape();
                        if (field.IsValidPosition(currentPiece, currentPiece.X, currentPiece.Y, rotated))
                        {
                            currentPiece.Rotate();
                        }
                    }
                    break;

                case ConsoleKey.Enter:
                    if (!paused)
                    {
                        HardDrop();
                    }
                    break;

                case ConsoleKey.C:
                    if (!paused)
                    {
                        HoldCurrentPiece();
                    }
                    break;

                case ConsoleKey.Escape:
                    ExitGame();
                    Environment.Exit(0);
                    break;
            }
        }

        private void UpdateGame()
        {
            if (field.IsValidPosition(currentPiece, currentPiece.X, currentPiece.Y + 1))
            {
                currentPiece.Y++;
            }
            else
            {
                LockPiece();
            }
        }

        private void HardDrop()
        {
            int dropped = 0;

            while (field.IsValidPosition(currentPiece, currentPiece.X, currentPiece.Y + 1))
            {
                currentPiece.Y++;
                dropped++;
            }

            score += dropped * 2;
            LockPiece();
        }

        private void HoldCurrentPiece()
        {
            if (holdUsedThisTurn)
            {
                return;
            }

            Tetromino savedCurrent = currentPiece.Clone();

            if (holdPiece == null)
            {
                holdPiece = new Tetromino((int[,])savedCurrent.Shape.Clone(), savedCurrent.Color, savedCurrent.Name);
                SpawnPiece();
            }
            else
            {
                Tetromino temp = holdPiece.Clone();
                holdPiece = new Tetromino((int[,])savedCurrent.Shape.Clone(), savedCurrent.Color, savedCurrent.Name);
                currentPiece = temp;
                currentPiece.X = fieldWidth / 2 - currentPiece.Shape.GetLength(1) / 2;
                currentPiece.Y = 0;

                if (!field.IsValidPosition(currentPiece, currentPiece.X, currentPiece.Y))
                {
                    gameOver = true;
                }
            }

            holdUsedThisTurn = true;
        }

        private void LockPiece()
        {
            field.Merge(currentPiece);

            int lines = field.ClearLines();
            if (lines > 0)
            {
                score += lines switch
                {
                    1 => 100,
                    2 => 300,
                    3 => 700,
                    4 => 1500,
                    _ => lines * 100
                };
            }

            level = score / 700 + 1;

            if (field.IsGameOver())
            {
                gameOver = true;
                return;
            }

            SpawnPiece();
        }

        private static void ExitGame()
        {
            Console.ResetColor();
            Console.Write("\x1b[0m\x1b[?25h");
            Console.Clear();
        }
    }

    internal class Program
    {
        private static void Main(string[] args)
        {
            TetrisGame game = new TetrisGame();
            game.Run();
        }
    }
}