using System;
using System.Linq;
using System.Collections.Generic;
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
            WriteIntro("<number-of-days>");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var argsArray = args.ToArray();

            if (argsArray.Length != 1)
                throw new Exception("<number-of-days> not specified");

            Cache.CollectGarbage(double.Parse(argsArray[0]));
        }
    }
}
