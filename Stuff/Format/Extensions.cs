using System;
using System.Collections.Generic;

namespace Stuff.Format
{
    public static class Extensions
    {
        public static bool TryGetValue(this IDictionary<string, object> obj, string key, out string value)
        {
            object str;
            value = null;
            if (obj.TryGetValue(key, out str))
            {
                value = str?.ToString();
                return true;
            }
            return false;
        }

        public static bool TryGetValue(this IDictionary<string, object> obj, string key, out bool value)
        {
            string str;
            value = false;
            if (obj.TryGetValue(key, out str))
            {
                value = bool.Parse(str);
                return true;
            }
            return false;
        }

        public static bool TryGetValue(this IDictionary<string, object> obj, string key, out int value)
        {
            string str;
            value = 0;
            if (obj.TryGetValue(key, out str))
            {
                value = int.Parse(str);
                return true;
            }
            return false;
        }

        public static IEnumerable<T> GetArray<T>(this IDictionary<string, object> obj, string name,
            Func<string, T> converter)
        {
            foreach (var e in obj.GetArray(name))
                yield return converter(e);
        }

        public static IEnumerable<string> GetArray(this IDictionary<string, object> obj, string name)
        {
            string array;
            return obj.TryGetValue(name, out array)
                ? array.Lines()
                : new string[0];
        }

        public static IEnumerable<string> Lines(this object array)
        {
            return array?.ToString().Lines();
        }

        public static IEnumerable<string> Lines(this string array)
        {
            if (array != null)
                foreach (var line in array.Split('\n'))
                    if (!string.IsNullOrWhiteSpace(line))
                        yield return line;
        }
    }
}