using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Stuff
{
    public static class Arguments
    {
        public static List<string> GetFiles(this IEnumerable<string> args, string pattern)
        {
            var array = args.ToArray();
            var result = new List<string>();
            VerifySwitchesOrThrow(array);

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

        public static string GetSingleArgumentOrThrow(this IEnumerable<string> args, string defValue = null)
        {
            var array = args.ToArray();
            VerifySwitchesOrThrow(array);

            if (array.Length == 1)
                return array[0];

            if (array.Length == 0 && defValue != null)
                return defValue;

            throw new ArgumentException("Expected one argument, but " + FlattenArgs(array) + " (" + array.Length + ") were given");
        }

        public static void VerifySwitchesOrThrow(this IEnumerable<string> args)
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
                throw new ArgumentException("Invalid command line switch(es): " + FlattenArgs(invalidSwitches));
        }

        public static string FlattenArgs(this IEnumerable<string> args)
        {
            return string.Join("', '", args).Quote();
        }

        public static string Relative(this string filename)
        {
            var dir = Directory.GetCurrentDirectory();
            if (dir.Length > 1 &&
                filename.Length > dir.Length &&
                filename.ToUpper().StartsWith(dir.ToUpper()))
                filename = filename.Substring(dir.Length + 1);

            return filename;
        }

        public static string Quote(this string str)
        {
            return "'" + (str ?? "<null>") + "'";
        }
    }
}
