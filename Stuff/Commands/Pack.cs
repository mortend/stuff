using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Stuff.Caching;
using Stuff.Processing;

namespace Stuff.Commands
{
    class Pack : StuffCommand
    {
        public Pack()
            : base("pack", "Packs stuff in zip archives and prepares for upload")
        {
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteIntro("<input directory> <output directory>");
        }

        public override void Execute(IEnumerable<string> args)
        {

        }
    }
}
