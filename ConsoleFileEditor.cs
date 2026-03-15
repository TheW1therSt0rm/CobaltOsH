using System.Text;

namespace CobaltOs.Com
{
    /// <summary>
    /// Minimal full-screen console file editor.
    /// Keys:
    ///   Arrow keys = move
    ///   Enter      = new line
    ///   Backspace  = delete left / merge lines
    ///   Delete     = delete right / merge lines
    ///   Tab        = insert 4 spaces
    ///   Ctrl+S     = save
    ///   Esc        = exit (asks if unsaved)
    /// </summary>
    public static class ConsoleFileEditor
    {
        public static int Edit(string path)
        {
            EnsureFileExists(path);

            var lines = LoadLines(path);
            int cursorLine = 0;
            int cursorCol = 0;
            int scrollTop = 0;
            bool modified = false;

#pragma warning disable CA1416 // Validate platform compatibility
            var originalCursorVisible = Console.CursorVisible;
#pragma warning restore CA1416 // Validate platform compatibility
            Console.CursorVisible = true;

            string? transientMessage = null;

            try
            {
                while (true)
                {
                    Render(path, lines, cursorLine, cursorCol, scrollTop, modified, transientMessage);
                    transientMessage = null;

                    EnsureCursorInBounds(lines, ref cursorLine, ref cursorCol);

                    int viewportHeight = GetViewportHeight();
                    scrollTop = EnsureCursorVisible(cursorLine, scrollTop, viewportHeight);

                    var key = Console.ReadKey(intercept: true);

                    if (key.Key == ConsoleKey.Escape)
                    {
                        if (!modified) return 0;

                        bool save = PromptYesNo("Unsaved changes. Save before exit? (Y/N)");
                        if (save)
                        {
                            try
                            {
                                SaveLines(path, lines);
                                return 0;
                            }
                            catch (Exception ex)
                            {
                                transientMessage = $"Save failed: {ex.Message}";
                                continue;
                            }
                        }

                        return 0;
                    }

                    if (key.Key == ConsoleKey.S && key.Modifiers.HasFlag(ConsoleModifiers.Control))
                    {
                        try
                        {
                            SaveLines(path, lines);
                            modified = false;
                            transientMessage = "Saved.";
                        }
                        catch (Exception ex)
                        {
                            transientMessage = $"Save failed: {ex.Message}";
                        }
                        continue;
                    }

                    if (HandleNavigation(key, lines, ref cursorLine, ref cursorCol))
                        continue;

                    if (key.Key == ConsoleKey.Tab)
                    {
                        InsertText(lines, cursorLine, ref cursorCol, "    ");
                        modified = true;
                        continue;
                    }

                    if (key.Key == ConsoleKey.Enter)
                    {
                        SplitLine(lines, ref cursorLine, ref cursorCol);
                        modified = true;
                        continue;
                    }

                    if (key.Key == ConsoleKey.Backspace)
                    {
                        Backspace(lines, ref cursorLine, ref cursorCol);
                        modified = true;
                        continue;
                    }

                    if (key.Key == ConsoleKey.Delete)
                    {
                        Delete(lines, ref cursorLine, ref cursorCol);
                        modified = true;
                        continue;
                    }

                    if (!char.IsControl(key.KeyChar))
                    {
                        InsertChar(lines, cursorLine, ref cursorCol, key.KeyChar);
                        modified = true;
                    }
                }
            }
            finally
            {
                Console.CursorVisible = originalCursorVisible;
                Console.ResetColor();
                Console.Clear();
            }
        }

        private static void EnsureFileExists(string path)
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            if (!File.Exists(path))
            {
                using var _ = File.Create(path); // must dispose to avoid locking
            }
        }

        private static List<string> LoadLines(string path)
        {
            var arr = File.ReadAllLines(path);
            var lines = arr.ToList();
            if (lines.Count == 0) lines.Add(string.Empty);
            return lines;
        }

        private static void SaveLines(string path, List<string> lines)
        {
            File.WriteAllLines(path, lines, Encoding.UTF8);
        }

        private static int GetViewportHeight() => Math.Max(1, Console.WindowHeight - 1);

        private static void Render(
            string path,
            List<string> lines,
            int cursorLine,
            int cursorCol,
            int scrollTop,
            bool modified,
            string? message)
        {
            int width = Console.WindowWidth;
            int height = Console.WindowHeight;
            int viewportHeight = GetViewportHeight();

            Console.SetCursorPosition(0, 0);

            for (int row = 0; row < viewportHeight; row++)
            {
                int lineIndex = scrollTop + row;
                string text = lineIndex < lines.Count ? lines[lineIndex] : string.Empty;

                if (text.Length > width) text = text[..width];
                else if (text.Length < width) text = text.PadRight(width);

                Console.Write(text);
            }

            Console.SetCursorPosition(0, height - 1);
            Console.BackgroundColor = ConsoleColor.DarkGray;
            Console.ForegroundColor = ConsoleColor.Black;

            string fileName = Path.GetFileName(path);
            string left = $"{fileName}  Ln {cursorLine + 1}, Col {cursorCol + 1}" + (modified ? "  *modified*" : "");
            string right = "Ctrl+S Save | Esc Exit";
            Console.Write(FitStatus(left, right, width));

            Console.ResetColor();

            if (!string.IsNullOrWhiteSpace(message))
            {
                Console.SetCursorPosition(0, height - 1);
                Console.BackgroundColor = ConsoleColor.DarkGray;
                Console.ForegroundColor = ConsoleColor.DarkRed;

                string msg = $" {message} ";
                if (msg.Length > width) msg = msg[..width];
                Console.Write(msg.PadRight(width));

                Console.ResetColor();
            }

            int cursorRowOnScreen = Clamp(cursorLine - scrollTop, 0, viewportHeight - 1);
            int cursorX = Clamp(cursorCol, 0, Math.Max(0, width - 1));
            Console.SetCursorPosition(cursorX, cursorRowOnScreen);
        }

        private static string FitStatus(string left, string right, int width)
        {
            if (width <= 0) return string.Empty;

            if (left.Length + 1 + right.Length <= width)
                return left + new string(' ', width - left.Length - right.Length) + right;

            int maxLeft = Math.Max(0, width - 1 - Math.Min(right.Length, width));
            string leftTrim = left.Length > maxLeft ? left[..maxLeft] : left;

            string rightTrim = right.Length > width ? right[..width] : right;

            if (leftTrim.Length >= width) return leftTrim[..width];

            int spaces = Math.Max(1, width - leftTrim.Length - Math.Min(rightTrim.Length, width));
            string combined = leftTrim + new string(' ', spaces);

            int remaining = width - combined.Length;
            if (remaining <= 0) return combined[..width];

            if (rightTrim.Length > remaining) rightTrim = rightTrim[^remaining..];
            return (combined + rightTrim).PadRight(width);
        }

        private static bool HandleNavigation(
            ConsoleKeyInfo key,
            List<string> lines,
            ref int cursorLine,
            ref int cursorCol)
        {
            switch (key.Key)
            {
                case ConsoleKey.UpArrow:
                    cursorLine = Math.Max(0, cursorLine - 1);
                    cursorCol = Math.Min(cursorCol, lines[cursorLine].Length);
                    return true;

                case ConsoleKey.DownArrow:
                    cursorLine = Math.Min(lines.Count - 1, cursorLine + 1);
                    cursorCol = Math.Min(cursorCol, lines[cursorLine].Length);
                    return true;

                case ConsoleKey.LeftArrow:
                    if (cursorCol > 0) cursorCol--;
                    else if (cursorLine > 0)
                    {
                        cursorLine--;
                        cursorCol = lines[cursorLine].Length;
                    }
                    return true;

                case ConsoleKey.RightArrow:
                    if (cursorCol < lines[cursorLine].Length) cursorCol++;
                    else if (cursorLine < lines.Count - 1)
                    {
                        cursorLine++;
                        cursorCol = 0;
                    }
                    return true;

                case ConsoleKey.Home:
                    cursorCol = 0;
                    return true;

                case ConsoleKey.End:
                    cursorCol = lines[cursorLine].Length;
                    return true;

                case ConsoleKey.PageUp:
                    cursorLine = Math.Max(0, cursorLine - GetViewportHeight());
                    cursorCol = Math.Min(cursorCol, lines[cursorLine].Length);
                    return true;

                case ConsoleKey.PageDown:
                    cursorLine = Math.Min(lines.Count - 1, cursorLine + GetViewportHeight());
                    cursorCol = Math.Min(cursorCol, lines[cursorLine].Length);
                    return true;

                default:
                    return false;
            }
        }

        private static void EnsureCursorInBounds(List<string> lines, ref int cursorLine, ref int cursorCol)
        {
            cursorLine = Clamp(cursorLine, 0, Math.Max(0, lines.Count - 1));
            cursorCol = Clamp(cursorCol, 0, lines[cursorLine].Length);
        }

        private static int EnsureCursorVisible(int cursorLine, int scrollTop, int viewportHeight)
        {
            if (cursorLine < scrollTop) return cursorLine;
            if (cursorLine >= scrollTop + viewportHeight) return cursorLine - viewportHeight + 1;
            return scrollTop;
        }

        private static void InsertChar(List<string> lines, int lineIndex, ref int col, char ch)
        {
            string line = lines[lineIndex];
            col = Clamp(col, 0, line.Length);
            lines[lineIndex] = line.Insert(col, ch.ToString());
            col++;
        }

        private static void InsertText(List<string> lines, int lineIndex, ref int col, string text)
        {
            string line = lines[lineIndex];
            col = Clamp(col, 0, line.Length);
            lines[lineIndex] = line.Insert(col, text);
            col += text.Length;
        }

        private static void SplitLine(List<string> lines, ref int lineIndex, ref int col)
        {
            string line = lines[lineIndex];
            col = Clamp(col, 0, line.Length);

            string left = line[..col];
            string right = line[col..];

            lines[lineIndex] = left;
            lines.Insert(lineIndex + 1, right);

            lineIndex++;
            col = 0;
        }

        private static void Backspace(List<string> lines, ref int lineIndex, ref int col)
        {
            if (col > 0)
            {
                string line = lines[lineIndex];
                col = Clamp(col, 0, line.Length);
                lines[lineIndex] = line.Remove(col - 1, 1);
                col--;
                return;
            }

            if (lineIndex == 0) return;

            string prev = lines[lineIndex - 1];
            string cur = lines[lineIndex];

            int newCol = prev.Length;
            lines[lineIndex - 1] = prev + cur;
            lines.RemoveAt(lineIndex);

            lineIndex--;
            col = newCol;
        }

        private static void Delete(List<string> lines, ref int lineIndex, ref int col)
        {
            string line = lines[lineIndex];
            col = Clamp(col, 0, line.Length);

            if (col < line.Length)
            {
                lines[lineIndex] = line.Remove(col, 1);
                return;
            }

            if (lineIndex >= lines.Count - 1) return;

            string next = lines[lineIndex + 1];
            lines[lineIndex] = line + next;
            lines.RemoveAt(lineIndex + 1);
        }

        private static bool PromptYesNo(string prompt)
        {
            Console.SetCursorPosition(0, Console.WindowHeight - 1);
            Console.ResetColor();
            Console.Write(prompt.PadRight(Console.WindowWidth));

            while (true)
            {
                var k = Console.ReadKey(intercept: true);
                if (k.Key == ConsoleKey.Y) return true;
                if (k.Key == ConsoleKey.N) return false;
            }
        }

        private static int Clamp(int v, int min, int max) => v < min ? min : (v > max ? max : v);
    }
}