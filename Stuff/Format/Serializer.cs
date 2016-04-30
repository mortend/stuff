using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Stuff.Format
{
    public static class Serializer
    {
        public const string DefaultIndent = "  ";

        public static string StringifyStuff(
            this IEnumerable<KeyValuePair<string, string>> stuff,
            bool skipEmpty = false,
            string indent = DefaultIndent)
        {
            return stuff
                .Select(x => new KeyValuePair<string, object>(x.Key, x.Value))
                .StringifyStuff(skipEmpty, indent);
        }

        public static string StringifyStuff(
            this IEnumerable<KeyValuePair<string, object>> stuff,
            bool skipEmpty = false,
            string indent = DefaultIndent)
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
                    if (skipEmpty && (
                            string.IsNullOrEmpty(str) ||
                            obj == null || obj.Equals(false) || obj.Equals(0)))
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
            string indent = DefaultIndent)
        {
            File.WriteAllText(filename, stuff.StringifyStuff(skipEmpty, indent));
        }

        public static void SaveStuff(
            this IEnumerable<KeyValuePair<string, object>> stuff,
            string filename,
            bool skipEmpty = false,
            string indent = DefaultIndent)
        {
            File.WriteAllText(filename, stuff.StringifyStuff(skipEmpty, indent));
        }

        public static void WriteConditional(this TextWriter w, string condition, string stuff,
            string indent = DefaultIndent)
        {
            if (!string.IsNullOrEmpty(condition))
            {
                w.WriteLine("if " + condition + " {");
                w.WriteLine(indent + stuff.Replace("\n", "\n" + indent));
                w.WriteLine("}");
            }
            else
                w.WriteLine(stuff);
        }
    }
}