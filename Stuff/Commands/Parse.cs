using System.Collections.Generic;
using Stuff.Options;
using Stuff.Format;

namespace Stuff.Commands
{
    class Parse : Command
    {
        public Parse()
            : base("parse", null)
        {
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("<directory|file|glob> ...");

            WriteLine("\nAvailable options:");
            WriteRow("-a, --all", "Expand all if/else blocks (everything is true)");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var all = false;

            var p = new OptionSet
            {
                { "a|all", x => all = x != null },
            };

            var extra = p.Parse(args);
            var flags = StuffFlags.Print | (all ? StuffFlags.AcceptAll : 0);

            foreach (var file in extra.ResolveFilenames())
                StuffFile.Load(file, flags);
        }
    }
}
