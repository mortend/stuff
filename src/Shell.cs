using System;
using System.Diagnostics;
using System.Text;

namespace Stuff
{
    public static class Shell
    {
        public static void Chmod(params string[] arguments)
        {
            Run("chmod", arguments);
        }

        public static void Ln(params string[] arguments)
        {
            Run("ln", arguments);
        }

        public static bool Readlink(params string[] arguments)
        {
            return Run("readlink", arguments, 1) == 0;
        }

        public static void Tar(params string[] arguments)
        {
            Run("tar", arguments);
        }

        public static void Unzip(params string[] arguments)
        {
            Run("unzip", arguments, 1); // 1 means a warning was given, no problem
        }

        public static void Zip(params string[] arguments)
        {
            Run("zip", arguments);
        }

        public static int Run(string command, string[] arguments, int acceptCode = 0)
        {
            for (int i = 0; i < arguments.Length; i++)
                if (arguments[i].IndexOf(' ') != -1)
                    arguments[i] = "\"" + arguments[i] + "\"";

            var proc = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = command,
                    Arguments = string.Join(" ", arguments),
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };

            var sb = new StringBuilder();
            var mutex = new Object();
            proc.OutputDataReceived += (sender, args) => { lock (mutex) { sb.AppendLine(args.Data); } };
            proc.ErrorDataReceived += (sender, args) => { lock (mutex) { sb.AppendLine(args.Data); } };
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            // Timeout after 10 minutes
            if (!proc.WaitForExit(1000*60*10))
            {
                proc.Kill();

                lock (mutex)
                    Console.WriteLine(sb);

                throw new InvalidOperationException(command.Quote() + " timed out after 10 minutes");
            }

            if (proc.ExitCode != 0 && proc.ExitCode != acceptCode)
            {
                // Print log on error
                lock (mutex)
                    Console.WriteLine(sb);

                throw new InvalidOperationException(command.Quote() + " failed with exit code " + proc.ExitCode);
            }

            return proc.ExitCode;
        }
    }
}
