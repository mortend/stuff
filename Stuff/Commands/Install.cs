using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Stuff.Options;
using Stuff.Caching;
using Stuff.Format;
using Stuff.Core;

namespace Stuff.Commands
{
    class Install : Command
    {
        public override string Name
        {
            get { return "install"; }
        }

        public override string Description
        {
            get { return "Downloads and installs stuff defined by *.stuff files"; }
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("[directory|file|glob ...]");
            
            WriteLine("\nAvailable options:");
            WriteRow("-a, --all",    "Expand all if/else blocks (everything is true)");
            WriteRow("-f, --force",  "Replace target directories, instead of early out");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var flags = StuffFlags.None;
            var p = new OptionSet
            {
                { "a|all", x => flags |= StuffFlags.AcceptAll },
                { "f|force", x => flags |= StuffFlags.Force },
            };

            if (!Installer.InstallAll(p.Parse(args).GetFiles()))
                throw new Exception("Install failed");
        }
    }
}
