using CobaltOs.Engine;
using CobaltOs.Discect;
using CobaltOs.Com;

namespace CobaltOs
{
    public class Program
    {
        public static void Main(string[] args)
        {
            if (args.Length == 0)
            {
                return;
            }

            string pathOs = args[0];

            if (!Directory.Exists(pathOs))
            {
                Directory.CreateDirectory(pathOs);
            }

            Commands.Init();
            int retCode = 0;

            while (retCode != -1)
            {
                Console.Write($"{pathOs} ");
                string? input = Console.ReadLine();
                if (input != null)
                {
                    (int, string[]) arguments = Split.Discect(input);
                    retCode = Run.RunCommand(arguments, pathOs);
                }
                Console.Write("\n");

                if (retCode > 0)
                {
                    Console.WriteLine($"Errored with: {retCode}");
                }
            }
        }
    }
}