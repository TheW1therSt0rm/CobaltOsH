namespace CobaltOs.Com
{
    public static class Commands
    {
        public static Dictionary<string, int> args = [];

        public static void Init()
        {
            args.Add("q", 0);
            args.Add("read", 1);
            args.Add("write", 2);
            args.Add("create", 3);
            args.Add("time", 4);
            args.Add("+", 5);
            args.Add("-", 6);
            args.Add("*", 7);
            args.Add("/", 8);
            args.Add("./", 9);
            args.Add("ErrorCodes", 10);
            args.Add("h", 11);
            args.Add("Help", 11);
        }
    }
}