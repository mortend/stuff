using System.Collections.Generic;
using Stuff.Options;
using Stuff.Format;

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

            WriteLine("\nAvailable options:");
            WriteRow("-a, --all",  "Expand all if/else blocks (everything is true)");
            WriteRow("-D<NAME>",   "Add define");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var flags = StuffFlags.Print;
            var defines = new List<string>();
            var p = new OptionSet
            {
                { "a|all", x => flags |= StuffFlags.AcceptAll },
                { "D=", x => defines.Add(x) }
            };

            foreach (var file in p.Parse(args).GetFiles())
                StuffFile.Load(
                    file,
                    flags,
                    defines.Count == 0
                        ? null
                        : defines);
        }
    }
}
