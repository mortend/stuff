using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Stuff.Format;
using Stuff.Options;

namespace Stuff.Commands
{
    class Sln : Command
    {
        public override string Name
        {
            get { return "sln"; }
        }

        public override string Description
        {
            get { return "Generates C# solution file(s)"; }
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
            var defines = new List<string>(StuffFile.DefaultDefines);
            string outName = null;
            var p = new OptionSet
            {
                { "a|all", x => flags |= StuffFlags.AcceptAll },
                { "f|force", x => flags |= StuffFlags.Force },
                { "o=|out=", x => outName = x },
                { "D=", defines.Add },
                { "U=", x => defines.Remove(x) }
            };

            foreach (var file in p.Parse(args).GetFiles("*.stuff-sln"))
                new Generator().Generate(file, flags, defines, outName);
        }

        class Generator
        {
            readonly StringBuilder _sln = new StringBuilder();
            readonly Dictionary<string, string> _solutionFolders = new Dictionary<string, string>();
            readonly Dictionary<string, string> _nestedProjects = new Dictionary<string, string>();
            readonly List<string> _projectGuids = new List<string>();
            string _outDir;

            public void Generate(string filename, StuffFlags flags, List<string> defines, string outName = null)
            {
                var solutionDir = Path.GetDirectoryName(filename);
                outName = outName != null
                    ? Path.GetFullPath(outName)
                    : Path.Combine(solutionDir, Path.GetFileNameWithoutExtension(filename) + ".sln");
                _outDir = Path.GetDirectoryName(outName);

                var cacheDirectory = Path.Combine(_outDir, ".stuff");
                var cacheName = Path.Combine(cacheDirectory, Path.GetFileName(outName));
                var cacheString = string.Join(" ", defines) + (
                        flags.HasFlag(StuffFlags.AcceptAll)
                            ? " --all"
                            : null
                    );

                try
                {
                    if (!flags.HasFlag(StuffFlags.Force) &&
                        File.Exists(cacheName) &&
                        File.GetLastWriteTimeUtc(filename) <= File.GetLastWriteTimeUtc(cacheName) &&
                        File.ReadAllText(cacheName) == cacheString)
                    {
                        Log.Verbose(filename.Relative() + ": Up-to-date");
                        return;
                    }
                }
                catch (Exception e)
                {
                    Log.Warning(cacheName.Relative() + ": " + e.Message);
                }

                _sln.AppendLine();
                _sln.AppendLine("Microsoft Visual Studio Solution File, Format Version 12.00");
                _sln.AppendLine("# Visual Studio 2012");
                _sln.AppendLine("VisualStudioVersion = 12.0.30723.0");
                _sln.AppendLine("MinimumVisualStudioVersion = 10.0.40219.1");

                foreach (var solutionFolder in StuffFile.Load(filename, flags, defines))
                {
                    var folderGuid = GetFolderGuid(solutionFolder.Key);

                    foreach (var projectPath in solutionFolder.Value
                            .Split('\n')
                            .Select(x => Path.Combine(solutionDir, x)))
                        if (Directory.Exists(projectPath))
                            foreach (var projectFile in Directory.EnumerateFiles(projectPath, "*.csproj"))
                                AddProjectFile(projectFile, folderGuid);
                        else if (File.Exists(projectPath))
                            AddProjectFile(projectPath, folderGuid);
                        else
                            Log.Warning(projectPath.Relative() + ": No C# project(s) found");
                }

                _sln.AppendLine("Global");
                _sln.AppendLine("\tGlobalSection(SolutionConfigurationPlatforms) = preSolution");
                _sln.AppendLine("\t\tDebug|Any CPU = Debug|Any CPU");
                _sln.AppendLine("\t\tRelease|Any CPU = Release|Any CPU");
                _sln.AppendLine("\tEndGlobalSection");
                _sln.AppendLine("\tGlobalSection(ProjectConfigurationPlatforms) = postSolution");

                foreach (var p in _projectGuids)
                {
                    _sln.AppendLine("\t\t" + p + ".Debug|Any CPU.ActiveCfg = Debug|Any CPU");
                    _sln.AppendLine("\t\t" + p + ".Debug|Any CPU.Build.0 = Debug|Any CPU");
                    _sln.AppendLine("\t\t" + p + ".Release|Any CPU.ActiveCfg = Release|Any CPU");
                    _sln.AppendLine("\t\t" + p + ".Release|Any CPU.Build.0 = Release|Any CPU");
                }

                _sln.AppendLine("\tEndGlobalSection");
                _sln.AppendLine("\tGlobalSection(SolutionProperties) = preSolution");
                _sln.AppendLine("\t\tHideSolutionNode = FALSE");
                _sln.AppendLine("\tEndGlobalSection");
                _sln.AppendLine("\tGlobalSection(NestedProjects) = preSolution");

                foreach (var e in _nestedProjects)
                    _sln.AppendLine("\t\t" + e.Key + " = " + e.Value);

                _sln.AppendLine("\tEndGlobalSection");
                _sln.AppendLine("EndGlobal");

                Log.WriteLine("out " + outName.Relative());
                File.WriteAllText(outName, _sln.ToString());

                Directory.CreateDirectory(cacheDirectory);
                File.WriteAllText(cacheName, cacheString);
            }

            void AddProjectFile(string path, string folderGuid)
            {
                try
                {
                    path = Path.GetFullPath(path);
                    var guid = GetProjectGuid(path);
                    var name = Path.GetFileNameWithoutExtension(path);
                    var relativeName = path;

                    if (relativeName.StartsWith(_outDir))
                        relativeName = relativeName.Substring(_outDir.Length + 1);

                    _projectGuids.Add(guid);
                    _nestedProjects.Add(guid, folderGuid);
                    
                    _sln.AppendLine("Project(\"{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}\") = \"" +
                                    name + "\", \"" + relativeName.Replace('/', '\\') + "\", \"" + guid + "\"");
                    _sln.AppendLine("EndProject");
                    
                    Log.Verbose("add " + relativeName);
                }
                catch (Exception e)
                {
                    Log.Error(path.Relative() + ": " + e.Message);
                }
            }

            string GetFolderGuid(string path)
            {
                string guid;
                if (!_solutionFolders.TryGetValue(path, out guid))
                {
                    guid = GenerateGuid();
                    var parent = Path.GetDirectoryName(path);
                    var name = Path.GetFileName(path);
                    
                    if (!string.IsNullOrEmpty(parent))
                        _nestedProjects.Add(guid, GetFolderGuid(parent));

                    _solutionFolders.Add(path, guid);
                    _sln.AppendLine("Project(\"{2150E333-8FDC-42A3-9474-1A3956D46DE8}\") = \"" +
                                    name + "\", \"" + name + "\", \"" + guid + "\"");
                    _sln.AppendLine("EndProject");
                }

                return guid;
            }

            string GetProjectGuid(string projectFile)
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
                var bytes = new byte[] 
                {
                    12, 34, 56, 78, 91, 111, 112, 123, 134, 145,
                    156, 178, 191, 211, 212, _guids++
                };

                return ("{" + new Guid(bytes) + "}").ToUpper();
            }
        }
    }
}
