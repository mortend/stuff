using System.Collections.Generic;
using Stuff.Caching;

namespace Stuff.Commands
{
    public class Collect : Command
    {
        public Collect()
            : base("gc", "Deletes files older than (5) days from download cache")
        {
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteIntro("");
        }

        public override void Execute(IEnumerable<string> args)
        {
            Cache.CollectGarbage();
        }
    }
}
