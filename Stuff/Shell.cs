using System;
using System.Diagnostics;
using System.Text;

namespace Stuff
{
    public static class Shell
    {
        public static void ln(params string[] arguments)
        {
            Run("ln", arguments);
        }

        public static bool readlink(params string[] arguments)
        {
            return Run("readlink", arguments, 1) == 0;
        }

        public static void unzip(params string[] arguments)
        {
            Run("unzip", arguments, 1); // 1 means a warning was given, no problem
        }

        public static void zip(params string[] arguments)
        {
            Run("zip", arguments);
        }

        public static int Run(string command, string[] arguments, int acceptAdditionalCode = 0)
        {
            for (int i = 0; i < arguments.Length; i++)
                if (arguments[i].IndexOf(' ') != -1)
                    arguments[i] = "\"" + arguments [i] + "\"";

            var proc = new Process {
                StartInfo = new ProcessStartInfo {
                    FileName = command,
                    Arguments = string.Join(" ", arguments),
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                }
            };

            var sb = new StringBuilder();
            proc.OutputDataReceived += (sender, args) => sb.AppendLine(args.Data);
            proc.ErrorDataReceived += (sender, args) => sb.AppendLine(args.Data);
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            proc.WaitForExit();

            if (proc.ExitCode != 0 && proc.ExitCode != acceptAdditionalCode)
            {
                // Print log on error
                Console.WriteLine(sb);
                throw new InvalidOperationException(command.Quote() + " failed with exit code " + proc.ExitCode);
            }

            return proc.ExitCode;
        }
    }
}
