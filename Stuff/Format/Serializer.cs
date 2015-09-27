using System.Collections.Generic;
using System.IO;

namespace Stuff.Format
{
    public static class Serializer
    {
        public static void SaveStuff(this Dictionary<string, string> stuff, string filename)
        {
            using (var w = new StreamWriter(filename))
            {
                foreach (var item in stuff)
                {
                    w.Write(item.Key.CreateLiteral());
                    w.Write(": ");
                    w.Write(item.Value.CreateLiteral());
                    w.Write('\n');
                }
            }
        }
    }
}
