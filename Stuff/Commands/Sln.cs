using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Stuff.Options;
using Stuff.Format;

namespace Stuff.Commands
{
    class Sln : Command
    {
        public override string Name
        {
            get { return "sln"; }
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("[directory|file|glob ...]");

            ColumnWidth = 22;
            WriteLine("\nAvailable options:");
            WriteRow("-a, --all",             "Expand all if/else blocks (everything is true)");
            WriteRow("-D, --define=<NAME>",   "Add define");
            WriteRow("-U, --undefine=<NAME>", "Remove define");
        }

        public override void Execute(IEnumerable<string> args)
        {
            var flags = StuffFlags.None;
            var defines = new List<string>();
            var p = new OptionSet
            {
                { "a|all", x => flags |= StuffFlags.AcceptAll },
                { "D=", defines.Add },
                { "U=", x => defines.Remove(x) }
            };

            foreach (var file in p.Parse(args).GetFiles("*.stuff-sln"))
                Generate(file,
                    StuffFile.Load(
                        file,
                        flags,
                        defines.Count == 0
                            ? null
                            : defines));
        }

        void Generate(string file, Dictionary<string, string> stuff)
        {
            var projectFiles = new List<string>();
            var solutionDir = Path.GetDirectoryName(file);

            foreach (var solutionFolder in stuff)
            {
                var folderName = Path.GetDirectoryName(solutionFolder.Key);

                foreach (var projectPath in solutionFolder.Value
                        .Split('\n')
                        .Select(x => Path.Combine(solutionDir, x)))
                    if (Directory.Exists(projectPath))
                        foreach (var projectFile in Directory.EnumerateFiles(projectPath, "*.csproj"))
                            projectFiles.Add(projectFile);
                    else if (File.Exists(projectPath))
                        projectFiles.Add(projectPath);
                    else
                        Log.Warning(projectPath.Relative() + ": Not found");
            }

            foreach (var projectFile in projectFiles)
            {
                try
                {
                    WriteLine(projectFile.Relative() + ": " + GetGuid(projectFile) + ": " + GenerateGuid());
                }
                catch (Exception e)
                {
                    Log.Error(projectFile.Relative() + ": " + e.Message);
                }
            }
        }

        string GetGuid(string projectFile)
        {
            const string begin = "<ProjectGuid>";
            const string end = "</ProjectGuid>";

            var xml = File.ReadAllText(projectFile);
            var a = xml.IndexOf(begin, StringComparison.Ordinal);

            if (a == -1)
                throw new Exception(begin + " not found");

            var b = xml.IndexOf(end, a + begin.Length, StringComparison.Ordinal);

            if (b == -1)
                throw new Exception(end + " not found");

            return xml.Substring(a + begin.Length, b - a - begin.Length);
        }

        byte _guids;
        string GenerateGuid()
        {
            var bytes = new byte[] {
                12, 34, 56, 78, 91, 111, 112, 123, 134, 145,
                156, 178, 191, 211, 212, _guids++
            };
            return ("{" + new Guid(bytes) + "}").ToUpper();
        }
    }
}
