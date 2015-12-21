using System;
using System.Collections.Generic;
using System.Linq;
using Stuff.Caching;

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
            WriteUsage("[number-of-days]");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var argsArray = args.ToArray();

            switch (argsArray.Length)
            {
                case 0:
                    Cache.CollectGarbage();
                    break;
                case 1:
                    Cache.CollectGarbage(double.Parse(argsArray[0]));
                    break;
                default:
                    throw new ArgumentException("Invalid number of arguments");
            }
        }
    }
}
