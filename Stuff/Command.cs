using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Stuff.Format;

namespace Stuff
{
    public abstract class Command
    {
        public const int DefaultWidth = 20;
        int _width = DefaultWidth;

        public virtual string Name        => null;
        public virtual string Description => null;

        public abstract void Help(IEnumerable<string> args);
        public abstract void Execute(IEnumerable<string> args);

        protected void WriteUsage(params string[] usages)
        {
            var first = true;
            foreach (var args in usages)
            {
                Write(first ? "Usage: " : "  or   ");
                Write(Root + " " + (
                        Name != null
                            ? Name + " " 
                            : ""
                    ));

                var i = 0;
                while (i < args.Length && (
                        char.IsLetter(args[i]) ||
                        char.IsWhiteSpace(args[i])
                    ))
                    Console.Write(args[i++]);

                if (i < args.Length)
                {
                    Console.ForegroundColor = ConsoleColor.DarkYellow;
                    Write(args.Substring(i));
                    Console.ResetColor();
                }

                Console.WriteLine();
                first = false;
            }

            if (Description != null)
                WriteLine("\n" + Description + ".");
        }

        protected void WriteHead(string line, int width = DefaultWidth)
        {
            _width = width;
            Log.WriteLine(ConsoleColor.Green, "\n" + line);
        }

        protected void WriteRow(string option, string description = null, bool optional = false)
        {
            Write("  " + (
                    string.IsNullOrEmpty(description)
                        ? option
                        : option.PadRight(_width) + " " + description
                            .Replace("\n", "\n   " + new string(' ', _width))
                ));

            if (optional)
            {
                Console.ForegroundColor = ConsoleColor.DarkYellow;
                Write(" [optional]");
                Console.ResetColor();
            }

            Console.WriteLine();
        }

        protected void WriteDefines()
        {
            WriteHead("Default defines");
            Console.WriteLine("  " + string.Join(" ", StuffFile.DefaultDefines));
        }

        protected void WriteLine(string line)
        {
            Console.WriteLine(line);
        }

        protected void Write(string value)
        {
            Console.Write(value);
        }

        static string _root;
        public static string Root
        {
            get { return _root ?? (_root = ExeName); }
            set { _root = value; }
        }

        public static string ExeName =>
            Path.GetFileNameWithoutExtension(Assembly.GetExecutingAssembly().Location).Replace('-', ' ');

        public static string ExeVersion
        {
            get
            {
                var fileVersionInfo = FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location);
                var versionParts = new List<string>(fileVersionInfo.FileVersion.Split('.'));

                while (versionParts.Count > 2 && versionParts[versionParts.Count - 1] == "0")
                    versionParts.RemoveAt(versionParts.Count - 1);

                return string.Join(".", versionParts);
            }
        }
    }
}