using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Stuff.Options;
using Stuff.Commands;

namespace Stuff
{
    public class Program : Command
    {
        readonly Command[] Commands =
        {
            new Parse(),
            new Install(),
            new Pack(),
            new Upload(),
            new Collect()
        };

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("COMMAND [args]", "--version");

            WriteLine("\nAvailable commands:");

            ColumnWidth = 10;
            foreach (var cmd in Commands.Where(x => x.Description != null))
                WriteRow(cmd.Name, cmd.Description);

            WriteLine("\nType '" + Root + " COMMAND --help' to get instructions for a command");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var showHelp = false;
            var showVersion = false;
            var showCmdRef = false;

            var p = new OptionSet
            {
                { "h|?|help", x => showHelp = x != null },
                { "v|verbose", x => Log.EnableVerbose = x != null },
                { "version", x => showVersion = x != null },
                { "cmd-ref", x => showCmdRef = x != null },
            };

            var extra = p.Parse(args);

            if (showVersion)
            {
                var fileVersionInfo = FileVersionInfo.GetVersionInfo(Assembly.GetExecutingAssembly().Location);
                var versionParts = new List<string>(fileVersionInfo.ProductVersion.Split('.'));

                while (versionParts.Count > 2 && versionParts[versionParts.Count - 1] == "0")
                    versionParts.RemoveAt(versionParts.Count - 1);

                WriteLine("Nazareth Stuff System version " + string.Join(".", versionParts));
                WriteLine("Copyright (C) 2015 Fusetools");
            }
            else if (showCmdRef)
            {
                WriteReference("--version");
                WriteReference("--help");

                foreach (var cmd in Commands)
                    WriteReference(cmd.Name, "--help");
            }
            else if (extra.Count == 0) // Implicit help on root command
            {
                Help(extra);
            }
            else
            {
                var cmdName = extra.First();
                var cmd = Commands.FirstOrDefault(x => x.Name == cmdName);

                if (cmd == null)
                    throw new Exception(cmdName.Quote() + " is not a valid command\n\nType '" + Root + " --help' to list available commands");

                if (showHelp)
                    cmd.Help(extra.Skip(1));
                else
                    cmd.Execute(extra.Skip(1));
            }
        }

        void WriteReference(params string[] args)
        {
            WriteLine("##### $ " + Root + " " + string.Join(" ", args));
            WriteLine("```html");
            Main(args);
            WriteLine("```");
            WriteLine("");
        }

        public Program()
            : base(null, null)
        {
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
