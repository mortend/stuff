using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.SqlServer.Server;
using Mono.Options;
using Stuff.Caching;
using Stuff.Processing;

namespace Stuff
{
    public static class Program
    {
        public static int Main(params string[] args)
        {
            try
            {
                if (args.Length > 1)
                {
                    switch (args[0])
                    {
                        case "install":
                        {
                            var exitCode = 0;
                            var tasks = new List<Task>();

                            foreach (var file in ResolveFiles(args.Skip(1)))
                                tasks.Add(Task.Factory.StartNew(() =>
                                {
                                    try
                                    {
                                        if (!Installer.InstallStuff(file))
                                            exitCode++;
                                    }
                                    catch (Exception e)
                                    {
                                        Log.Fatal(e.Message);
                                        exitCode++;
                                    }
                                }));

                            Task.WaitAll(tasks.ToArray());
                            Cache.CollectGarbage();
                            return exitCode;
                        }
                        case "pack":
                        {
                            var p = new OptionSet
                            {
                            
                            };

                            return 0;
                        }
                    }
                }

                Console.WriteLine("Usage: stuff install [directories] [stuff-files] ...");
                return 1;
            }
            catch (Exception e)
            {
                Log.Fatal(e.Message);
                return 1;
            }
        }

        static IEnumerable<string> ResolveFiles(IEnumerable<string> args, string pattern = "*.stuff")
        {
            var result = new List<string>();

            foreach (var arg in args)
                if (Directory.Exists(arg))
                    foreach (var file in Directory.EnumerateFiles(arg, pattern, SearchOption.TopDirectoryOnly))
                        result.Add(file);
                else
                    foreach (var file in Directory.EnumerateFiles(Directory.GetCurrentDirectory(), arg, SearchOption.TopDirectoryOnly))
                        result.Add(file);

            if (result.Count == 0)
                throw new Exception("No input files");

            return result;
        }
    }
}
