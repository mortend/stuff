using System;
using System.Collections.Generic;
using System.Linq;
using Stuff.Http;

namespace Stuff.Commands
{
    public class Collect : Command
    {
        public override string Name
        {
            get { return "gc"; }
        }

        public override string Description
        {
            get { return "Deletes files older than specified number of days from download cache"; }
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("[number-of-days]   (default: 14)");
        }

        public override void Execute(IEnumerable<string> args)
        {
            Cache.CollectGarbage(double.Parse(args.FirstOrDefault() ?? "14"));
        }
    }
}
