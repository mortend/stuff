using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Stuff
{
    public static class Arguments
    {
        static readonly bool[] Invalid;

        static Arguments()
        {
            var list = new List<bool>();
            foreach (var c in Path.GetInvalidPathChars().Concat(new [] { '*' }))
            {
                int i = c;
                while (i >= list.Count)
                    list.Add(false);
                list[i] = true;
            }

            Invalid = list.ToArray();
        }

        public static bool IsValidPath(this string path)
        {
            if (string.IsNullOrEmpty(path))
                return false;

            for (int i = 0; i < path.Length; i++)
                if (path[i] < Invalid.Length && Invalid[path[i]])
                    return false;

            return true;
        }

        public static bool IsFullPath(this string path)
        {
            return path.IsValidPath() && Path.IsPathRooted(path);
        }

        public static List<string> GetFiles(this IEnumerable<string> args, string pattern)
        {
            var array = args.ToArray();
            var result = new List<string>();
            VerifySwitches(array);

            if (!array.Any())
                array = new[] { "." };

            foreach (var arg in array)
                if (File.Exists(arg))
                    result.Add(Path.GetFullPath(arg));
                else if (Directory.Exists(arg))
                    foreach (var file in Directory.EnumerateFiles(arg, pattern, SearchOption.TopDirectoryOnly))
                        result.Add(Path.GetFullPath(file));
                else if (arg.IndexOf('*') != -1)
                    foreach (var file in Directory.EnumerateFiles(Directory.GetCurrentDirectory(), arg, SearchOption.TopDirectoryOnly))
                        result.Add(Path.GetFullPath(file));
                else
                    throw new FileNotFoundException("No such file or directory: " + arg);

            if (result.Count == 0)
                throw new ArgumentException("No input files");

            return result;
        }

        public static string GetSingleArgument(this IEnumerable<string> args, string defValue = null)
        {
            var array = args.ToArray();
            VerifySwitches(array);

            if (array.Length == 1)
                return array[0];

            if (array.Length == 0 && defValue != null)
                return defValue;

            throw new ArgumentException("Expected one argument, but " + array.JoinQuoted() + " (" + array.Length + ") were given");
        }

        public static void VerifySwitches(this IEnumerable<string> args)
        {
            List<string> invalidSwitches = null;

            foreach (var s in args)
            {
                if (s.StartsWith("-") && !File.Exists(s))
                {
                    if (invalidSwitches == null)
                        invalidSwitches = new List<string>();

                    invalidSwitches.Add(s);
                }
            }

            if (invalidSwitches != null)
                throw new ArgumentException("Invalid command line switch(es): " + invalidSwitches.JoinQuoted());
        }

        public static string JoinQuoted(this IEnumerable<string> args)
        {
            return string.Join("', '", args).Quote();
        }

        public static string Relative(this string filename)
        {
            try
            {
                return filename.Relative(Directory.GetCurrentDirectory());
            }
            catch
            {
                // GetCurrentDirectory() can throw on OS X if there's no current directory.
                // If that happens just return the original filename
                return filename;
            }
        }

        public static string Relative(this string filename, string dir)
        {
            if (PlatformDetection.IsWindows)
            {
                // Convert drive letters to uppercase to avoid bugs:
                if (filename.Length > 1 && filename[1] == ':' && char.IsLower(filename[0]))
                    filename = char.ToUpperInvariant(filename[0]) + filename.Substring(1);
                if (dir.Length > 1 && dir[1] == ':' && char.IsLower(dir[0]))
                    dir = char.ToUpperInvariant(dir[0]) + dir.Substring(1);
            }

            if (filename == dir)
                return "";

            dir = dir.TrimEnd(Path.DirectorySeparatorChar);
            if (dir.Length > 1 &&
                filename.Length > dir.Length &&
                filename.ToUpperInvariant().StartsWith((dir + Path.DirectorySeparatorChar).ToUpperInvariant()))
                return filename.Substring(dir.Length + 1);

            if (dir.IndexOf(Path.DirectorySeparatorChar) == -1 ||
                filename.IndexOf(Path.DirectorySeparatorChar) == -1)
                return filename;

            var dirParts = dir.Split(Path.DirectorySeparatorChar);
            var fileParts = filename.Split(Path.DirectorySeparatorChar);

            int s = 0;
            while (s < Math.Min(dirParts.Length, fileParts.Length - 1) && dirParts[s] == fileParts[s])
                s++;

            var sb = new StringBuilder();

            for (int i = s; i < dirParts.Length; i++)
                sb.Append(".." + Path.DirectorySeparatorChar);

            for (int i = s; i < fileParts.Length - 1; i++)
                sb.Append(fileParts[i] + Path.DirectorySeparatorChar);

            // Keep trailing slash if specified
            if (!string.IsNullOrEmpty(fileParts.Last()))
                sb.Append(fileParts.Last());

            var result = sb.ToString();
            // Don't return a longer than input filename
            return result.Length < filename.Length
                    ? result
                    : filename;
        }

        public static string Quote(this string str)
        {
            return "'" + (str ?? "<null>") + "'";
        }
    }
}
