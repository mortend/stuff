using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Stuff.Options;
using Stuff.Caching;
using Stuff.Format;
using Stuff.Processing;

namespace Stuff.Commands
{
    class Install : Command
    {
        public Install()
            : base("install", "Downloads and installs stuff defined by *.stuff files")
        {
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("[<directory|file|glob> ...]");
            
            WriteLine("\nAvailable options:");
            WriteRow("-a, --all", "Expand all if/else blocks (everything is true)");
            WriteRow("-f, --force", "Replace target directories, instead of early out");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var all = false;
            var force = false;

            var p = new OptionSet
            {
                { "a|all", x => all = x != null },
                { "f|force", x => force = x != null },
            };

            var extra = p.Parse(args);
            var tasks = new List<Task>();
            var failed = false;

            StuffFlags flags = 0;
            if (all)
                flags |= StuffFlags.AcceptAll;
            if (force)
                flags |= StuffFlags.Force;

            if (extra.Count == 0)
                extra.Add(".");

            foreach (var file in extra.ResolveFilenames())
                tasks.Add(Task.Factory.StartNew(
                    () =>
                    {
                        try
                        {
                            if (!Installer.Install(file, flags))
                                failed = true;
                        }
                        catch (Exception e)
                        {
                            Log.Error(e.Message);
                            failed = true;
                        }
                    }));

            Task.WaitAll(tasks.ToArray());
            Cache.CollectGarbage(14.0); // Collect every 14th day

            if (failed)
                throw new Exception("Install failed");
        }
    }
}
