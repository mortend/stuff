using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Stuff.Options;
using Stuff.Http;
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

            ColumnWidth = 22;
            WriteLine("\nAvailable options:");
            WriteRow("-a, --all",             "Expand all if/else blocks (everything is true)");
            WriteRow("-f, --force",           "Don't early out if up-to-date, replace all directories");
            WriteRow("-D, --define=<NAME>",   "Add define");
            WriteRow("-U, --undefine=<NAME>", "Remove define");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var flags = StuffFlags.None;
            var defines = new List<string>(StuffFile.DefaultDefines);
            var p = new OptionSet
            {
                { "a|all", x => flags |= StuffFlags.AcceptAll },
                { "f|force", x => flags |= StuffFlags.Force },
                { "D=", defines.Add },
                { "U=", x => defines.Remove(x) }
            };

            if (!Installer.InstallAll(
                    p.Parse(args).GetFiles("*.stuff"),
                    flags,
                    defines))
                throw new Exception("Install failed");
        }
    }
}
