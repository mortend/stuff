using System;
using System.Diagnostics;
using System.Text;

namespace Stuff
{
    public static class SystemCommands
    {
        public static void ln(params string[] arguments)
        {
            Run("ln", arguments);
        }

        public static void unzip(params string[] arguments)
        {
            StringBuilder sb;
            var exitCode = Run("unzip", arguments, out sb);

            if (exitCode != 0 && exitCode != 1)
            {
                Console.WriteLine(sb);
                throw new Exception("'unzip' failed with exit code " + exitCode);
            }
        }

        public static void zip(params string[] arguments)
        {
            Run("zip", arguments);
        }

        public static void Run(string command, params string[] arguments)
        {
            StringBuilder sb;
            var exitCode = Run(command, arguments, out sb);

            if (exitCode != 0)
            {
                Console.WriteLine(sb);
                throw new Exception(command.Quote() + " failed with exit code " + exitCode);
            }
        }

        public static int Run(string command, string[] arguments, out StringBuilder output)
        {
            for (int i = 0; i < arguments.Length; i++)
                if (arguments[i].IndexOf(' ') != -1)
                    arguments[i] = "\"" + arguments [i] + "\"";

            var proc = new Process {
                StartInfo = new ProcessStartInfo {
                    FileName = command,
                    Arguments = string.Join(" ", arguments),
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                }
            };

            var sb = output = new StringBuilder();
            proc.OutputDataReceived += (sender, args) => sb.AppendLine(args.Data);
            proc.ErrorDataReceived += (sender, args) => sb.AppendLine(args.Data);
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            proc.WaitForExit();
            return proc.ExitCode;
        }
    }
}

