using System.Collections.Generic;

namespace Stuff.Format
{
    public class StuffMap : Dictionary<string, StuffItem>
    {
        readonly HashSet<string> _filesUpper = new HashSet<string>();

        public void AddFile(string filename)
        {
            _filesUpper.Add(filename.ToUpperInvariant());
        }

        public bool ContainsFile(string filename)
        {
            return _filesUpper.Contains(filename.ToUpperInvariant());
        }

        public Dictionary<string, string> Flatten()
        {
            var map = new Dictionary<string, string>();
            foreach (var e in this)
                map[e.Key] = e.Value.ToString();

            return map;
        }
    }
}