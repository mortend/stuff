using System;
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
    }
}
