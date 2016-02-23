using System.Collections.Generic;

namespace Stuff.Format
{
    public class StuffMap : Dictionary<string, StuffItem>
    {
        public readonly HashSet<string> FilesUpper = new HashSet<string>();

        public Dictionary<string, string> Flatten()
        {
            var map = new Dictionary<string, string>();
            foreach (var e in this)
                map[e.Key] = e.Value.ToString();

            return map;
        }
    }
}