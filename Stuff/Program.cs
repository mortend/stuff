using System;
using System.Collections.Generic;
using System.Linq;
using Stuff.Commands;
using Stuff.Options;

namespace Stuff
{
    public class Program : Command
    {
        readonly Command[] _commands =
        {
            new Install(),
            new Clean(),
            new Pack(),
            new Push(),
            new Collect(),
            new Parse(),
            new Sln(),
            new Symlink()
        };

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("COMMAND [args]", "--version");
            WriteHead("Available commands", 11);

            foreach (var cmd in _commands.Where(x => x.Description != null))
                WriteRow(cmd.Name, cmd.Description);

            WriteLine("\nType '" + Root + " COMMAND --help' to get instructions for a command");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var showHelp = false;
            var showVersion = false;
            var showCmdRef = false;
            var input = new OptionSet
                {
                    {"h|?|help", x => showHelp = x != null},
                    {"v|verbose", x => Log.EnableVerbose = x != null},
                    {"version", x => showVersion = x != null},
                    {"cmd-ref", x => showCmdRef = x != null}
                }
                .Parse(args);

            if (showVersion)
            {
                WriteLine("Nazareth Stiff System version " + ExeVersion);
                WriteLine("Copyright (C) 2015-2016 Fusetools");
            }
            else if (showCmdRef)
            {
                WritePage("--version");
                WritePage();

                foreach (var cmd in _commands)
                    WritePage(cmd.Name, "--help");
            }
            else if (input.Count == 0) // Implicit help on root command
            {
                Help(input);
            }
            else
            {
                var cmdName = input.First();

                // Deprecated command
                if (cmdName == "upload")
                {
                    Log.Warning("'upload' is deprecated -- please use 'push' from now on.");
                    cmdName = "push";
                }

                var cmd = _commands.FirstOrDefault(x => x.Name == cmdName);

                if (cmd == null)
                    throw new ArgumentException(cmdName.Quote() + " is not a valid command -- type '" + Root + " --help' to list available commands");

                if (showHelp)
                    cmd.Help(input.Skip(1));
                else
                    cmd.Execute(input.Skip(1));
            }
        }

        void WritePage(params string[] args)
        {
            Log.WriteLine(ConsoleColor.Blue, "##### $ " + Root + " " +
                string.Join(" ", args).Replace(" --help", ""));
            Log.WriteLine(ConsoleColor.Blue, "```");
            Main(args);
            Log.WriteLine(ConsoleColor.Blue, "```");
            Log.WriteLine(ConsoleColor.Blue, "");
        }

        public static int Main(params string[] args)
        {
            try
            {
                new Program().Execute(args);
                return 0;
            }
            catch (Exception e)
            {
                Log.Fatal(e.Message);
                return 1;
            }
        }
    }
}