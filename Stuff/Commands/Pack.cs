using System;
using System.Collections.Generic;
using Stuff.Options;
using Stuff.Core;

namespace Stuff.Commands
{
    class Pack : Command
    {
        public override string Name
        {
            get { return "pack"; }
        }

        public override string Description
        {
            get { return "Packs stuff in zip file(s) and creates *.stuff-upload file"; }
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("[options] [input-directory]");

            WriteLine("\nAvailable options:");
            WriteRow("--name=VALUE",        "Specify *.stuff-upload name");
            WriteRow("--suffix=VALUE",      "Append suffix to zip filename(s) [optional]");
            WriteRow("--output-dir=PATH",   "Specify output directory [optional]");
            WriteRow("--install-dir=PATH",  "Specify installation directory [optional]");
            WriteRow("--modular",           "Enable modular mode (creates multiple zips based on *.stuff-pack files)");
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
                throw new ArgumentException("--name was not specified");

            packer.Pack(input.GetSingleArgumentOrThrow("."));
        }
    }
}
