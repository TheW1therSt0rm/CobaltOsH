using CobaltOs.Com;

namespace CobaltOs.Discect
{
    public class Split
    {
        public static List<Exception> errors = [];

        public static (int com, string[] args) Discect(string arg)
        {
            string[] splitArg = arg.Split(' ', StringSplitOptions.TrimEntries);
            int com = IsDigit(splitArg[0]) ? 1 : 0;

            List<string> args = [..splitArg];
            if (args.Count != 0 && args.Count > com) args.RemoveAt(com);
            
            try
            {
                com = Commands.args[splitArg[com]];
            }
            catch (Exception e)
            {
                errors.Add(e);
                com = -1;
            }

            return (com, [..args]);
        }

        static bool IsDigit(string x)
        {
            foreach (char y in x)
            {
                string digits = "0123456789";
                if (digits.Contains(y)) return true;
            }
            return false;
        }
    }
}