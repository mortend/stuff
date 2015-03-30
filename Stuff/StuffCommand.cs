using System;
using System.IO;
using System.Collections.Generic;

namespace Stuff
{
    public abstract class StuffCommand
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

        protected StuffCommand(string name, string desc)
        {
            Name = name;
            Description = desc;
        }

        public abstract void Help(IEnumerable<string> args);
        public abstract void Execute(IEnumerable<string> args);

        protected void WriteLine(string line)
        {
            Console.WriteLine(line);
        }

        protected int HelpItemWidth
        {
            get;
            set;
        }

        protected void WriteHelpItem(string option, string description = null)
        {
            if (string.IsNullOrEmpty(description))
                Console.WriteLine("   " + option);
            else
                Console.WriteLine("   {0,-" + (HelpItemWidth > 0 ? HelpItemWidth : 18) + "} {1}", option, description);
        }

        protected void WriteIntro(params string[] usages)
        {
            var first = true;

            foreach (var args in usages)
            {
                if (first)
                    Console.Write("Usage: ");
                else
                    Console.Write("  or   ");

                WriteLine("stuff " + (Name != null ? Name + " " : "") + args);
                first = false;
            }

            if (Description != null)
                WriteLine("\n" + Description);
        }

        public static IEnumerable<string> ResolveFiles(IEnumerable<string> args, string pattern = "*.stuff")
        {
            var result = new List<string>();

            foreach (var arg in args)
                if (Directory.Exists(arg))
                    foreach (var file in Directory.EnumerateFiles(arg, pattern, SearchOption.TopDirectoryOnly))
                        result.Add(file);
                else
                    foreach (var file in Directory.EnumerateFiles(Directory.GetCurrentDirectory(), arg, SearchOption.TopDirectoryOnly))
                        result.Add(file);

            if (result.Count == 0)
                throw new Exception("No input files");

            return result;
        }
    }
}
