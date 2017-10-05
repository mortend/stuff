using System;
using System.IO;

namespace Stuff
{
    public static class Log
    {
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
            lock (Console.Out)
                if (args == null || args.Length == 0)
                    writer.WriteLine(format);
                else
                    writer.WriteLine(format, args);
        }

        static void WriteLine(TextWriter writer, ConsoleColor color, string format, params object[] args)
        {
            lock (Console.Out)
            {
                try
                {
                    Console.Write(""); // Workaround state leak triggered by Uno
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

        public static void Write(ConsoleColor color, string format)
        {
            lock (Console.Out)
            {
                try
                {
                    Console.ForegroundColor = color;
                    Console.Write(format);
                }
                finally
                {
                    Console.ResetColor();
                }
            }
        }
    }
}