using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Stuff.Caching;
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
            WriteIntro("<directory|file|glob> ...");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var failed = false;
            var tasks = new List<Task>();

            foreach (var file in args.ResolveFilenames())
                tasks.Add(Task.Factory.StartNew(
                    () =>
                    {
                        try
                        {
                            if (!Installer.Install(file))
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
