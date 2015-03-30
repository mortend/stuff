using System;
using System.Linq;
using System.Collections.Generic;
using Mono.Options;
using Stuff.Commands;

namespace Stuff
{
    public class Program : Command
    {
        readonly Command[] Commands =
        {
            new Install(),
            new Pack(),
            new Upload(),
            new Collect()
        };

        public override void Help(IEnumerable<string> args)
        {
            WriteIntro("<command> <args>", "--version");

            WriteLine("\nAvailable commands:");

            ItemWidth = 10;
            foreach (var cmd in Commands)
                WriteItem(cmd.Name, cmd.Description);

            WriteLine("\nType `stuff <command> --help` to get instructions for a command");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var optHelp = false;
            var optVersion = false;

            var p = new OptionSet
            {
                { "h|?|help", x => optHelp = x != null },
                { "version", x => optVersion = x != null },
            };

            var extra = p.Parse(args);

            if (optVersion)
            {
                WriteLine("Nazareth Stuff System");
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
                    throw new Exception("'" + cmdName + "' is not a valid command\n\nType `stuff --help` to list available commands");

                if (optHelp)
                    cmd.Help(extra.Skip(1));
                else
                    cmd.Execute(extra.Skip(1));
            }
        }

        Program()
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
