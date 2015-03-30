using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Stuff.Caching;
using Stuff.Processing;
using Mono.Options;

namespace Stuff.Commands
{
    class Pack : Command
    {
        public Pack()
            : base("pack", "Packs stuff in zip archives and prepares for upload")
        {
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteIntro("[options] <input directory>");

            ItemWidth = 15;
            WriteLine("\nAvailable options:");
            WriteItem("--name=", "Resulting stuff-upload filename");
            WriteItem("--suffix=", "Appends suffix to zip filenames (optional)");
            WriteItem("--output-dir=", "Sets Output directory (optional)");
            WriteItem("--modular", "Enables modular mode (creates multiple zips based on *.stuff-pack files)");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var packer = new Packer();
            var p = new OptionSet
            {
                { "name=", x => packer.Name = x },
                { "suffix=", x => packer.OptionalSuffix = x },
                { "output-dir=", x => packer.OutputDirectory = x },
                { "modular", x => packer.Modular = x != null }
            };

            var input = p.Parse(args);

            if (input.Count != 1)
                throw new Exception("Expected one input directory");

            packer.Pack(input[0]);
        }
    }
}
