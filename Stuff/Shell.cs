using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace Stuff
{
    public static class Shell
    {
        public static void Ln(params string[] arguments)
        {
            Run("ln", arguments);
        }

        public static bool Readlink(params string[] arguments)
        {
            return Run("readlink", arguments, 1) == 0;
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
            proc.OutputDataReceived += (sender, args) => sb.AppendLine(args.Data);
            proc.ErrorDataReceived += (sender, args) => sb.AppendLine(args.Data);
            proc.Start();
            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            // Timeout after 10 minutes
            if (!proc.WaitForExit(1000*60*10))
            {
                proc.Kill();
                Console.WriteLine(sb);
                throw new InvalidOperationException(command.Quote() + " timed out after 10 minutes");
            }

            if (proc.ExitCode != 0 && proc.ExitCode != acceptCode)
            {
                // Print log on error
                Console.WriteLine(sb);
                throw new InvalidOperationException(command.Quote() + " failed with exit code " + proc.ExitCode);
            }

            return proc.ExitCode;
        }

        public static void CreateDirectory(string path)
        {
            if (path.Length > 1 && !Directory.Exists(path))
            {
                CreateDirectory(Path.GetDirectoryName(path));
                Log.Verbose("mkdir " + path.Relative());
                var di = Directory.CreateDirectory(path);

                // Hide directory when starts with a dot
                if (di.Name.Length > 0 && di.Name[0] == '.')
                    di.Attributes |= FileAttributes.Hidden;
            }
        }

        public static void DeleteFile(string name)
        {
            if (!File.Exists(name))
                return;

            try
            {
                Log.Verbose("rm " + name.Relative());
                File.Delete(name);
            }
            catch (Exception e)
            {
                Log.Warning("Failed to delete " + name.Relative() + ": " + e.Message);
            }
        }

        public static void DeleteDirectory(string name)
        {
            if (!Directory.Exists(name))
                return;

            try
            {
                Log.Verbose("rm -rf " + name.Relative());
                Directory.Delete(name, true);
            }
            catch (Exception e)
            {
                Log.Warning("Failed to delete " + name.Relative() + ": " + e.Message);
            }
        }
    }
}
