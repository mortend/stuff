using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Stuff.Caching;
using Stuff.Processing;

namespace Stuff.Commands
{
    class Install : StuffCommand
    {
        public Install()
            : base("install", "Installs stuff from stuff files")
        {
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteIntro("<directory/file/glob> ...");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var failed = false;
            var tasks = new List<Task>();

            foreach (var file in ResolveFiles(args))
                tasks.Add(Task.Factory.StartNew(() =>
                {
                    try
                    {
                        using (var stuff = new Installer(file))
                            if (!stuff.Install())
                                failed = true;
                    }
                    catch (Exception e)
                    {
                        Log.Error(e.Message);
                        failed = true;
                    }
                }));

            Task.WaitAll(tasks.ToArray());
            Cache.CollectGarbage();

            if (failed)
                throw new Exception("Install failed");
        }
    }
}
