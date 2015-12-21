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
        }

        public override void Execute(IEnumerable<string> args)
        {
            var flags = StuffFlags.Print;
            var p = new OptionSet
            {
                { "a|all", x => flags |= StuffFlags.AcceptAll },
            };

            var extra = p.Parse(args);

            foreach (var file in extra.GetFiles())
                StuffFile.Load(file, flags);
        }
    }
}
