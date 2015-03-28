using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Stuff.Caching;
using Stuff.Processing;

namespace Stuff
{
    public static class Program
    {
        public static int Main(params string[] args)
        {
            var exitCode = 0;
            var tasks = new List<Task>();

            if (args.Length > 1)
            {
                switch (args[0])
                {
                    case "install":
                    {
                        foreach (var file in EnumerateStuffFiles(args.Skip(1)))
                            tasks.Add(Task.Factory.StartNew(() =>
                            {
                                try
                                {
                                    if (!Installer.InstallStuff(file))
                                        exitCode++;
                                }
                                catch (Exception e)
                                {
                                    Logger.Fatal(e.Message);
                                    exitCode++;
                                }
                            }));

                        goto EXIT;
                    }
                }
            }

            Console.WriteLine("Usage: stuff install [directories] [stuff-files] ...");
            exitCode++;

        EXIT:
            Task.WaitAll(tasks.ToArray());
            Cache.CollectGarbage();
            return exitCode;
        }

        static IEnumerable<string> EnumerateStuffFiles(IEnumerable<string> args)
        {
            foreach (var arg in args)
                if (Directory.Exists(arg))
                    foreach (var file in Directory.EnumerateFiles(arg, "*.stuff", SearchOption.TopDirectoryOnly))
                        yield return file;
                else
                    foreach (var file in Directory.EnumerateFiles(Directory.GetCurrentDirectory(), arg, SearchOption.TopDirectoryOnly))
                        yield return file;
        }
    }
}
