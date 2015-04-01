using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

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

        protected Command(string name, string desc)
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

        protected int ItemWidth
        {
            get;
            set;
        }

        protected void WriteItem(string option, string description = null)
        {
            if (string.IsNullOrEmpty(description))
                Console.WriteLine("   " + option);
            else
                Console.WriteLine("   {0,-" + (ItemWidth > 0 ? ItemWidth : 18) + "} {1}", option, description);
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

        public string FlattenArgs(IEnumerable<string> args)
        {
            return "'" + string.Join("', '", args) + "'";
        }

        public void VerifySwitchesOrThrow(IEnumerable<string> args)
        {
            List<string> invalidSwitches = null;

            foreach (var s in args)
            {
                if (s.StartsWith("-") && !File.Exists(s))
                {
                    if (invalidSwitches == null)
                        invalidSwitches = new List<string>();

                    invalidSwitches.Add(s);
                }
            }

            if (invalidSwitches != null)
                throw new Exception("Invalid command line switch(es): " + FlattenArgs(invalidSwitches));
        }

        public string GetSingleArgumentOrThrow(IEnumerable<string> args, string defValue = null)
        {
            VerifySwitchesOrThrow(args);

            var array = args.ToArray();

            if (array.Length == 1)
                return array[0];

            if (array.Length == 0 && defValue != null)
                return defValue;

            throw new Exception("Expected one argument, but " + FlattenArgs(array) + " (" + array.Length + ") were given");
        }

        public List<string> ResolveFilenames(IEnumerable<string> args, string pattern = "*.stuff")
        {
            VerifySwitchesOrThrow(args);

            var result = new List<string>();

            foreach (var arg in args)
                if (File.Exists(arg))
                    result.Add(Path.GetFullPath(arg));
                else if (Directory.Exists(arg))
                    foreach (var file in Directory.EnumerateFiles(arg, pattern, SearchOption.TopDirectoryOnly))
                        result.Add(Path.GetFullPath(file));
                else
                    foreach (var file in Directory.EnumerateFiles(Directory.GetCurrentDirectory(), arg, SearchOption.TopDirectoryOnly))
                        result.Add(Path.GetFullPath(file));

            if (result.Count == 0)
                throw new Exception("No input files");

            return result;
        }
    }
}
