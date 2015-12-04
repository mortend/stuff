using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Stuff
{
    public abstract class Command
    {
        public string Name
        {
            get;
            private set;
        }

        public string Description
        {
            get;
            private set;
        }

        protected Command(string name = null, string desc = null)
        {
            Name = name;
            Description = desc;
        }

        public abstract void Help(IEnumerable<string> args);
        public abstract void Execute(IEnumerable<string> args);

        protected int ColumnWidth
        {
            get; set;
        }

        protected void WriteRow(string option, string description = null)
        {
            var width = ColumnWidth > 0 ? ColumnWidth + 1 : 19;
            WriteLine(string.IsNullOrEmpty(description)
                ? "  " + option
                : "  " + option.PadRight(width) + " " + description.Replace("\n", "\n   " + new string(' ', width)));
        }

        protected void WriteUsage(params string[] usages)
        {
            var first = true;

            foreach (var args in usages)
            {
                Write(first ? "Usage: " : "  or   ");
                WriteLine(Root + " " + (Name != null ? Name + " " : "") + args);
                first = false;
            }

            if (Description != null)
                WriteLine("\n" + Description);
        }

        protected void WriteLine(string line)
        {
            Console.WriteLine(line);
        }

        protected void Write(string line)
        {
            Console.Write(line);
        }

        private static string _root;
        public static string Root
        {
            get { return _root ?? (_root = ExeName); }
            set { _root = value; }
        }

        static string ExeName
        {
            get
            {
                try
                {
                    return Path.GetFileNameWithoutExtension(Assembly.GetExecutingAssembly().Location).Replace('-', ' ');
                }
                catch
                {
                    return "stuff";
                }
            }
        }
    }
}
