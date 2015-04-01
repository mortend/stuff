using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Stuff.Format
{
    public static class StuffSerializer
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
