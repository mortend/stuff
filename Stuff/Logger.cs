using System;

namespace Stuff
{
    public static class Logger
    {
        static readonly object _mutex = new object();

        public static void Fatal(string format, params object[] args)
        {
            Log(ConsoleColor.Red, "FATAL ERROR: " + format, args);
        }

        public static void Error(string format, params object[] args)
        {
            Log(ConsoleColor.Red, "ERROR: " + format, args);
        }

        public static void Warning(string format, params object[] args)
        {
            Log(ConsoleColor.Yellow, "WARNING: " + format, args);
        }

        public static void Info(string format, params object[] args)
        {
            Log(ConsoleColor.Cyan, format, args);
        }

        private static void Log(ConsoleColor color, string format, params object[] args)
        {
            lock (_mutex)
                try
                {
                    Console.ForegroundColor = color;

                    if (args == null || args.Length == 0)
                        Console.WriteLine(format);
                    else
                        Console.WriteLine(format, args);
                }
                finally
                {
                    Console.ResetColor();
                }
        }
    }
}