using System.Collections.Generic;
using Stuff.Core;

namespace Stuff.Commands
{
    class Clean : Command
    {
        public override string Name => "clean";
        public override string Description => "Removes stuff installed from *.stuff files";

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("[directory|file|glob ...]");
        }

        public override void Execute(IEnumerable<string> args)
        {
            Installer.CleanAll(args.GetFiles("*.stuff"));
        }
    }
}