namespace CobaltOs.Engine
{
    public static class Run
    {
        public static int RunCommand((int com, string[] args) command, string pathOs)
        {
            int l = command.args.Length;

            if (command.com == 0) // quit 
            {
                return l == 0 ? -1 : 1;
            }
            else if (command.com == 1) // read
            {
                if (l == 1)
                {
                    string path = @$"{pathOs}\{command.args[0]}";

                    if (!File.Exists(path))
                    {
                        Console.WriteLine($"File {command.args[0]} doesn't exist");

                        return 2;
                    }

                    foreach (string line in File.ReadAllLines(@$"{pathOs}\{command.args[0]}"))
                    {
                        Console.WriteLine(line);
                    }
                }

                return l != 1 ? 1 : 0;
            }
            else if (command.com == 2) // write
            {
                if (l == 1)
                {
                    string path = Path.Combine(pathOs, command.args[0]);

                    // Full-screen editor (Esc to exit, Ctrl+S to save)
                    return Com.ConsoleFileEditor.Edit(path);
                }

                return 1;
            }
            else if (command.com == 3) // create
            {
                if (l == 1)
                {
                    string path = Path.Combine(pathOs, command.args[0]);

                    if (!File.Exists(path))
                    {
                        using var _ = File.Create(path);
                    }
                    else
                    {
                        Console.WriteLine($"File {command.args[0]} exists on the os");
                    }
                }

                return l != 1 ? 1 : 0;
            }
            else if (command.com == 4)
            {
                Console.WriteLine(DateOnly.FromDateTime(DateTime.Now));
                Console.WriteLine(TimeOnly.FromDateTime(DateTime.Now));
                return l == 0 ? 0 : 1;
            }
            else if (command.com == 5)
            {
                if (l == 2)
                {
                    if (!float.TryParse(command.args[0], out float x))
                    {
                        return 3;
                    }
                    if (!float.TryParse(command.args[1], out float y))
                    {
                        return 3;
                    }
                    
                    Console.WriteLine(x + y);
                }

                return l != 2 ? 1 : 0;
            }
            else if (command.com == 6)
            {
                if (l == 2)
                {
                    if (!float.TryParse(command.args[0], out float x))
                    {
                        return 3;
                    }
                    if (!float.TryParse(command.args[1], out float y))
                    {
                        return 3;
                    }
                    
                    Console.WriteLine(x - y);
                }

                return l != 2 ? 1 : 0;
            }
            else if (command.com == 7)
            {
                if (l == 2)
                {
                    if (!float.TryParse(command.args[0], out float x))
                    {
                        return 3;
                    }
                    if (!float.TryParse(command.args[1], out float y))
                    {
                        return 3;
                    }
                    
                    Console.WriteLine(x * y);
                }

                return l != 2 ? 1 : 0;
            }
            else if (command.com == 8)
            {
                if (l == 2)
                {
                    if (!float.TryParse(command.args[0], out float x))
                    {
                        return 3;
                    }
                    if (!float.TryParse(command.args[1], out float y))
                    {
                        return 3;
                    }
                    
                    Console.WriteLine(x / y);
                }

                return l != 2 ? 1 : 0;
            }
            else if (command.com == 9)
            {
                if (l == 1)
                {
                    return Runs.Runner.Run(pathOs, command.args[0], Path.GetExtension(command.args[0]));
                }

                return 1;
            }
            else if (command.com == 10)
            {
                Console.WriteLine("1 - Is called when there isn't the correct amount of args");
                Console.WriteLine("2 - Is called when a file doesn't exist on the os");
                Console.WriteLine("3 - Is called when converting a string to a number doesn't work");
                Console.WriteLine("4 - Is called when a program errors");
                Console.WriteLine("5 - Is called when a command doesn't exist");
                
                return l == 0 ? 0 : 1;
            }
            else if (command.com == 11)
            {
                Console.WriteLine("Commands Are");
                Console.WriteLine("q                  - quits");
                Console.WriteLine("read <file path>   - reads a file");
                Console.WriteLine("write <file path>  - opens up a text editor for a file");
                Console.WriteLine("create <file path> - creates a new file");
                Console.WriteLine("time               - tells you the time and date");
                Console.WriteLine("<n> + <n>          - adds two numbers");
                Console.WriteLine("<n> - <n>          - subtracts two numbers");
                Console.WriteLine("<n> * <n>          - multiplies two numbers");
                Console.WriteLine("<n> / <n>          - divides two numbers");
                Console.WriteLine("./ <file path>     - runs a file");
                Console.WriteLine("ErrorCodes         - prints out all error codes");

                return l == 0 ? 0 : 1;
            }

            return 5;
        }

        static void Debug((int com, string[] args) command)
        {
            Console.Write($"{command.com} ");
            foreach (string arg in command.args)
            {
                Console.Write($"{arg} ");
            }
            Console.Write("\n");
        }
    }
}