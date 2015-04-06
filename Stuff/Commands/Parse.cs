using System;
using System.Collections.Generic;
using Stuff.Format;

namespace Stuff.Commands
{
    class Parse : Command
    {
        public Parse()
            : base("parse", null)
        {
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteIntro("<directory/file/glob> ...");
        }

        public override void Execute(IEnumerable<string> args)
        {
            foreach (var file in args.ResolveFilenames())
                StuffFile.Load(file, true);
        }
    }
}
