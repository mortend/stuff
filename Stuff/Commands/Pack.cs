using System;
using System.Collections.Generic;
using Stuff.Processing;
using Mono.Options;

namespace Stuff.Commands
{
    class Pack : Command
    {
        public Pack()
            : base("pack", "Packs stuff in zip file(s) and creates *.stuff-upload file")
        {
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteIntro("[options] <input directory>");

            ItemWidth = 15;
            WriteLine("\nAvailable options:");
            WriteItem("--name=", "Specify resulting *.stuff-upload name");
            WriteItem("--suffix=", "Append suffix to zip filename(s) (optional)");
            WriteItem("--output-dir=", "Specify output directory (optional)");
            WriteItem("--install-dir=", "Specify installation directory (optional)");
            WriteItem("--modular", "Enable modular mode (creates multiple zips based on *.stuff-pack files)");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var packer = new Packer();
            var p = new OptionSet
            {
                { "name=", x => packer.Name = x },
                { "suffix=", x => packer.OptionalSuffix = x },
                { "output-dir=", x => packer.OutputDirectory = x },
                { "install-dir=", x => packer.InstallDirectory = x },
                { "modular", x => packer.Modular = x != null }
            };

            var input = p.Parse(args);

            if (packer.Name == null)
                throw new Exception("--name= not specified");

            packer.Pack(input.GetSingleArgumentOrThrow());
        }
    }
}
