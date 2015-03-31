using System;
using System.Text;
using System.Diagnostics;

namespace Stuff
{
    public static class SystemCommands
    {
        public static void Run(string command, params string[] arguments)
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

            var sb = new StringBuilder();
            proc.OutputDataReceived += (sender, args) => sb.AppendLine(args.Data);
            proc.ErrorDataReceived += (sender, args) => sb.AppendLine(args.Data);
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            proc.WaitForExit();

            if (proc.ExitCode != 0)
            {
                Console.WriteLine(sb);
                throw new Exception("`" + command + "` failed with exit code " + proc.ExitCode);
            }
        }
    }
}

