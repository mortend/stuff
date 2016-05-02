using System;
using System.IO;

namespace Stuff
{
    public static class Log
    {
        static readonly object Mutex = new object();
        public static bool EnableVerbose;

        public static void Fatal(string format, params object[] args)
        {
            WriteLine(Console.Error, "ERROR: " + format, args);
        }

        public static void Error(string format, params object[] args)
        {
            WriteLine(Console.Error, ConsoleColor.Red, "ERROR: " + format, args);
        }

        public static void Warning(string format, params object[] args)
        {
            WriteLine(Console.Error, ConsoleColor.Yellow, "WARNING: " + format, args);
        }

        public static void Verbose(string format, params object[] args)
        {
            if (EnableVerbose)
                WriteLine(Console.Out, ConsoleColor.Gray, format, args);
        }

        public static void WriteLine(string format, params object[] args)
        {
            WriteLine(Console.Out, format, args);
        }

        public static void WriteLine(ConsoleColor color, string format, params object[] args)
        {
            WriteLine(Console.Out, color, format, args);
        }

        public static void WriteLine(TextWriter writer, string format, params object[] args)
        {
            lock (Mutex)
                if (args == null || args.Length == 0)
                    writer.WriteLine(format);
                else
                    writer.WriteLine(format, args);
        }

        static void WriteLine(TextWriter writer, ConsoleColor color, string format, params object[] args)
        {
            lock (Mutex)
            {
                try
                {
                    Console.ForegroundColor = color;
                    
                    if (args == null || args.Length == 0)
                        writer.WriteLine(format);
                    else
                        writer.WriteLine(format, args);
                }
                finally
                {
                    Console.ResetColor();
                }
            }
        }
    }
}