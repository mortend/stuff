using System;

namespace Stuff
{
    public static class Log
    {
        static readonly object _mutex = new object();
        public static bool EnableVerbose = true;

        public static void Fatal(string format, params object[] args)
        {
            WriteLine(ConsoleColor.Red, "FATAL ERROR: " + format, args);
        }

        public static void Error(string format, params object[] args)
        {
            WriteLine(ConsoleColor.Red, "ERROR: " + format, args);
        }

        public static void Warning(string format, params object[] args)
        {
            WriteLine(ConsoleColor.Yellow, "WARNING: " + format, args);
        }

        public static void Verbose(string format, params object[] args)
        {
            if (EnableVerbose)
                WriteLine(ConsoleColor.Gray, format, args);
        }

        public static void WriteLine(string format, params object[] args)
        {
            lock (_mutex)
                if (args == null || args.Length == 0)
                    Console.WriteLine(format);
                else
                    Console.WriteLine(format, args);
        }

        public static void WriteLine(ConsoleColor color, string format, params object[] args)
        {
            lock (_mutex)
                try
                {
                    Console.ForegroundColor = color;
                    WriteLine(format, args);
                }
                finally
                {
                    Console.ResetColor();
                }
        }
    }
}
