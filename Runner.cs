using System.Diagnostics;

namespace CobaltOs.Engine.Runs
{
    public static class Runner
    {
        public static int Run(string osPath, string file, string type)
        {
            string path = Path.Combine(osPath, file);

            if (!File.Exists(path))
            {
                Console.WriteLine($"File {file} doesn't exists on the os");
                return 3;
            }

            Console.WriteLine(file);
            Console.WriteLine(type);

            Process proc;

            if (type == ".exe")
                proc = Process.Start(path);
            else
            {
                CompileResult result = CompilerRunner.RunExternal(new (SourceType.External, [file], [], file[..^type.Length] + ".exe"));
                return result.ExitCode;
            }

            while (!proc.HasExited)
            {
                // wait
            }

            int exitCode = proc.ExitCode;

            proc.Close();

            return exitCode == 0 ? 0 : 4;
        }
    }
}