using System.Collections.Generic;
using Stuff.Caching;

namespace Stuff.Commands
{
    public class CacheGC : StuffCommand
    {
        public CacheGC()
            : base("gc", "Deletes all files in download cache older than (5) days")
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
