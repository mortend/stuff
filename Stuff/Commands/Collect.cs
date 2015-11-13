using System;
using System.Collections.Generic;
using System.Linq;
using Stuff.Caching;

namespace Stuff.Commands
{
    public class Collect : Command
    {
        public Collect()
            : base("gc", "Deletes files older than specified number of days from download cache")
        {
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("<number-of-days>");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var argsArray = args.ToArray();

            if (argsArray.Length != 1)
                throw new Exception("<number-of-days> was not specified");

            Cache.CollectGarbage(double.Parse(argsArray[0]));
        }
    }
}
