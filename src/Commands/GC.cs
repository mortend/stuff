using System.Collections.Generic;
using System.Linq;
using Stuff.Core;
using Stuff.Options;

namespace Stuff.Commands
{
    public class GC : Command
    {
        public override string Name        => "gc";
        public override string Description => "Deletes files older than specified number of days from the download cache";

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("[options] [number-of-days]");
            WriteLine("By default this deletes files that aren't used in the last 14 days.");

            WriteHead("Available options");
            WriteRow("-s, --share", "Clean STUFF_SHARE instead of the local cache");

            WriteEnvironment();
            WriteLine("\nNothing is deleted from STUFF_SHARE by default.");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var share = false;
            var days = double.Parse(
                new OptionSet {
                    { "s|share", x => share = true }
                }.Parse(args).FirstOrDefault() ?? "14");

            if (share)
                DownloadCache.CollectShare(days);
            else
                DownloadCache.CollectGarbage(days);
        }
    }
}