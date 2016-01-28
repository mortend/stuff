using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Stuff.Format
{
    public static class Serializer
    {
        public static string StringifyStuff(this Dictionary<string, string> stuff)
        {
            var sb = new StringBuilder();

            foreach (var item in stuff)
            {
                sb.Append(item.Key.CreateLiteral());
                sb.Append(": ");
                if (string.IsNullOrEmpty(item.Value) ||
                    item.Value.IndexOf('\n') == -1)
                    sb.Append(item.Value.CreateLiteral());
                else
                {
                    sb.Append("[\n");
                    foreach (var e in item.Value.Split('\n'))
                        sb.Append("    " + e.CreateLiteral() + "\n");
                    sb.Append(']');
                }
                sb.Append('\n');
            }

            return sb.ToString().Trim();
        }

        public static void SaveStuff(this Dictionary<string, string> stuff, string filename)
        {
            File.WriteAllText(filename, stuff.StringifyStuff());
        }
    }
}
