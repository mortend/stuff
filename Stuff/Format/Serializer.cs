using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Stuff.Format
{
    public static class Serializer
    {
        public static IEnumerable<T> GetArray<T>(this Dictionary<string, string> file, string name,
            Func<string, T> converter)
        {
            foreach (var e in file.GetArray(name))
                yield return converter(e);
        }

        public static IEnumerable<string> GetArray(this Dictionary<string, string> file, string name)
        {
            string array;
            return file.TryGetValue(name, out array)
                ? array.Lines()
                : new string[0];
        }

        public static IEnumerable<string> Lines(this string array)
        {
            foreach (var line in array.Split('\n'))
                if (!string.IsNullOrWhiteSpace(line))
                    yield return line;
        }

        public static string StringifyStuff(
            this IEnumerable<KeyValuePair<string, string>> stuff,
            bool skipEmpty = false,
            string indent = "  ")
        {
            return stuff
                .Select(x => new KeyValuePair<string, object>(x.Key, x.Value))
                .StringifyStuff(skipEmpty, indent);
        }

        public static string StringifyStuff(
            this IEnumerable<KeyValuePair<string, object>> stuff,
            bool skipEmpty = false,
            string indent = "  ")
        {
            var sb = new StringBuilder();

            foreach (var item in stuff)
            {
                var obj = item.Value;
                var str = obj?.ToString();
                if (str != null && str.IndexOf('\n') != -1)
                    obj = str.Split('\n');

                if (!(obj is string) && obj is IEnumerable)
                {
                    var list = item.Value as IReadOnlyList<object>;
                    if (list == null)
                    {
                        list = new List<object>();
                        foreach (var e in (IEnumerable) item.Value)
                            ((List<object>) list).Add(e);
                    }

                    if (skipEmpty && list.Count == 0)
                        continue;

                    sb.Append(item.Key.Literal());
                    sb.Append(": [\n");

                    foreach (var e in list)
                    {
                        sb.Append(indent);
                        sb.Append(e.Literal());
                        sb.AppendLine();
                    }

                    sb.Append(']');
                }
                else
                {
                    if (skipEmpty && string.IsNullOrEmpty(str))
                        continue;

                    sb.Append(item.Key.Literal());
                    sb.Append(": ");
                    sb.Append(str.Literal());
                }

                sb.AppendLine();
            }

            return sb.ToString().Trim();
        }

        public static void SaveStuff(
            this IEnumerable<KeyValuePair<string, string>> stuff,
            string filename,
            bool skipEmpty = false,
            string indent = "  ")
        {
            File.WriteAllText(filename, stuff.StringifyStuff(skipEmpty, indent));
        }

        public static void SaveStuff(
            this IEnumerable<KeyValuePair<string, object>> stuff,
            string filename,
            bool skipEmpty = false,
            string indent = "  ")
        {
            File.WriteAllText(filename, stuff.StringifyStuff(skipEmpty, indent));
        }

        public static void WriteConditional(this TextWriter w, string condition, string stuff)
        {
            if (!string.IsNullOrEmpty(condition))
            {
                w.WriteLine("if " + condition + " {");
                w.WriteLine("    " + stuff.Replace("\n", "\n    "));
                w.WriteLine("}");
            }
            else
                w.WriteLine(stuff);
        }
    }
}