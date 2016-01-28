using System.Collections.Generic;
using Stuff.Format;
using Stuff.Options;

namespace Stuff.Commands
{
    class Parse : Command
    {
        public override string Name
        {
            get { return "parse"; }
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("[directory|file|glob ...]");

            ColumnWidth = 22;
            WriteLine("\nAvailable options:");
            WriteRow("-a, --all",             "Expand all if/else blocks (everything is true)");
            WriteRow("-D, --define=<NAME>",   "Add define");
            WriteRow("-U, --undefine=<NAME>", "Remove define");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var flags = StuffFlags.Print;
            var defines = new List<string>(StuffFile.DefaultDefines);
            var p = new OptionSet
            {
                { "a|all", x => flags |= StuffFlags.AcceptAll },
                { "D=", defines.Add },
                { "U=", x => defines.Remove(x) }
            };

            foreach (var file in p.Parse(args).GetFiles("*.stuff"))
                StuffFile.Load(
                    file,
                    flags,
                    defines);
        }
    }
}
