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
            new Upload(),
            new Collect(),
            new Parse(),
            new Sln(),
            new Symlink()
        };

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("COMMAND [args]", "--version");

            WriteLine("\nAvailable commands:");

            ColumnWidth = 11;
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
                WriteReference("--version");
                WriteReference("--help");

                foreach (var cmd in _commands)
                    WriteReference(cmd.Name, "--help");
            }
            else if (input.Count == 0) // Implicit help on root command
            {
                Help(input);
            }
            else
            {
                var cmdName = input.First();
                var cmd = _commands.FirstOrDefault(x => x.Name == cmdName);

                if (cmd == null)
                    throw new ArgumentException(cmdName.Quote() + " is not a valid command\n\nType '" + Root + " --help' to list available commands");

                if (showHelp)
                    cmd.Help(input.Skip(1));
                else
                    cmd.Execute(input.Skip(1));
            }
        }

        void WriteReference(params string[] args)
        {
            WriteLine("##### $ " + Root + " " + string.Join(" ", args));
            WriteLine("```");
            Main(args);
            WriteLine("```");
            WriteLine("");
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