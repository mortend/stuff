using System.Collections.Generic;
using System.Linq;
using Stuff.Core;

namespace Stuff.Commands
{
    public class Collect : Command
    {
        public override string Name        => "gc";
        public override string Description => "Deletes files older than specified number of days from the download cache";

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("[number-of-days]   (default: 14)");
        }

        public override void Execute(IEnumerable<string> args)
        {
            DownloadCache.CollectGarbage(double.Parse(args.FirstOrDefault() ?? "14"));
        }
    }
}