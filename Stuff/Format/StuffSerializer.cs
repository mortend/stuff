using System;
using System.IO;
using System.Collections.Generic;

namespace Stuff.Format
{
    public static class StuffSerializer
    {
        public static void SaveStuff(this Dictionary<string, string> stuff, string filename, string indent = null)
        {
            using (var w = new StreamWriter(filename))
            {
                foreach (var item in stuff)
                {
                    if (indent != null)
                        w.Write(indent);

                    w.Write(item.Key.CreateLiteral());
                    w.Write(": ");
                    w.Write(item.Value.CreateLiteral());
                    w.Write('\n');
                }
            }
        }
    }
}
