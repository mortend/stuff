using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Stuff
{
    public static class Program
    {
        public static int Main(params string[] args)
        {
            var exitCode = 0;
            var tasks = new List<Task>();

            foreach (var file in args)
                tasks.Add(Task.Factory.StartNew(() =>
                {
                    try
                    {
                        if (!StuffProcessor.ProcessFile(file))
                            exitCode++;
                    }
                    catch (Exception e)
                    {
                        Logger.Fatal(e.Message);
                        exitCode++;
                    }
                }));

            Task.WaitAll(tasks.ToArray());
            StuffCache.CollectGarbage();

            return exitCode;
        }
    }
}
