using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Stuff.Format
{
    public class StuffFile : List<StuffItem>
    {
        public static readonly Dictionary<string, bool> DefaultConstants = new Dictionary<string, bool>
        {
            { "WINDOWS", PlatformDetection.IsWindows },
            { "WIN32", PlatformDetection.IsWindows },
            { "OSX", PlatformDetection.IsMac },
            { "DARWIN", PlatformDetection.IsMac },
            { "MAC", PlatformDetection.IsMac },
            { "LINUX", PlatformDetection.IsLinux },
            { "UNIX", !PlatformDetection.IsWindows },
            { "ARM", PlatformDetection.IsArm },
            { "X86", !PlatformDetection.IsArm && IntPtr.Size == 4 },
            { "X64", !PlatformDetection.IsArm && IntPtr.Size == 8 },
        };

        public static IEnumerable<string> DefaultDefines
        {
            get { return DefaultConstants.Where(x => x.Value).Select(x => x.Key); }
        }

        public static Dictionary<string, string> Load(string filename, StuffFlags flags = 0, IEnumerable<string> optionalDefines = null)
        {
            return Parse(filename, File.ReadAllText(filename), File.ReadAllText, flags, optionalDefines);
        }

        public static Dictionary<string, string> Parse(string filename, string stuff, Func<string, string> requireResolver = null, StuffFlags flags = 0, IEnumerable<string> optionalDefines = null)
        {
            var file = new StuffFile(
                filename,
                flags.HasFlag(StuffFlags.AcceptAll)
                    ? null
                    : new HashSet<string>(
                        (optionalDefines ?? DefaultDefines)
                            .Select(x => x.ToUpper())));

            file.Parse(stuff, flags.HasFlag(StuffFlags.Print));
            var result = file.Flatten(requireResolver).Flatten();

            // Workaround to avoid side-effect when StuffFlags.AcceptAll is set
            if (flags.HasFlag(StuffFlags.AcceptAll))
                foreach (var e in Parse(filename, stuff, requireResolver, 0, optionalDefines))
                    if (!result.ContainsKey(e.Key) || result[e.Key].IndexOf('\n') == -1)
                        result[e.Key] = e.Value;

            if (flags.HasFlag(StuffFlags.Print))
                Log.WriteLine(result.StringifyStuff());

            return result;
        }

        public readonly string Filename;
        public readonly string ParentDirectory;
        public readonly HashSet<string> Defines;

        public StuffFile(string filename, HashSet<string> defines)
        {
            Filename = filename;
            ParentDirectory = Path.GetDirectoryName(filename);
            Defines = defines;
        }

        public void Parse(string stuff, bool printTokens = false)
        {
            var parser = new Parser(this, stuff);

            if (printTokens)
            {
                if (Defines != null)
                    Log.WriteLine(string.Join(" ", Defines));
                
                foreach (var token in parser)
                    Log.WriteLine(
                        Filename.Relative() +
                        "(" + token.LineNumber + "." + token.LinePosition +
                        ") <" + token.Type + "> " + token);
            }

            Clear();
            parser.Parse();
        }

        public StuffMap Flatten(Func<string, string> requireResolver = null)
        {
            var map = new StuffMap();
            Flatten(map, this, requireResolver);
            return map;
        }

        static void Flatten(StuffMap map, StuffFile file, Func<string, string> requireResolver = null)
        {
            map.AddFile(file.Filename);

            foreach (var item in file)
            {
                try
                {
                    switch (item.Type)
                    {
                        case StuffItemType.Require:
                        {
                            var filename = item.Value.Replace('/', Path.DirectorySeparatorChar);

                            if (filename.IsValidPath())
                            {
                                filename = Path.GetFullPath(Path.Combine(file.ParentDirectory, filename));

                                if (File.Exists(filename))
                                {
                                    Require(filename, map, file, requireResolver);
                                    break;
                                }
                            }

                            if (filename.IndexOf('*') == -1)
                                Log.Verbose(file.Filename.Relative() + "(" + item.LineNumber + "): File not found");
                            else
                                foreach (var foundFile in Directory.EnumerateFiles(file.ParentDirectory, filename))
                                    if (!map.ContainsFile(foundFile))
                                        Require(foundFile, map, file, requireResolver);
                            break;
                        }
                        case StuffItemType.Append:
                        {
                            StuffItem value;
                            if (map.TryGetValue(item.Key, out value))
                                value.Next = item;
                            else
                                map[item.Key] = item;
                            break;
                        }
                        default:
                            map[item.Key] = item;
                            break;
                    }
                }
                catch (Exception e)
                {
                    throw new FormatException(file.Filename.Relative() + "(" + item.LineNumber + "): " + e.Message, e);
                }
            }
        }

        static void Require(string filename, StuffMap map, StuffFile file, Func<string, string> requireResolver = null)
        {
            // Early out on circular include
            if (map.ContainsFile(filename))
                return;

            if (requireResolver == null)
                throw new NotSupportedException("'require' is not supported because a 'requireResolver' was not provided");

            var includeFile = new StuffFile(filename, file.Defines);
            includeFile.Parse(requireResolver(filename));
            Flatten(map, includeFile, requireResolver);
        }

        public void Add(string key, string value, int lineNumber, StuffItemType type)
        {
            Add(new StuffItem(this, type, lineNumber, key, Environment.ExpandEnvironmentVariables(value ?? "")));
        }
    }
}
