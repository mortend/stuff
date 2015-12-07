using System;
using System.Text.RegularExpressions;

namespace Stuff.Caching
{
    public static class Slug
    {
        // http://stackoverflow.com/questions/2920744/url-slugify-algorithm-in-c
        public static string GenerateSlug(this string phrase, int max)
        {
            string str = phrase.ToLower();
            // invalid chars           
            str = Regex.Replace(str, @"[^a-z0-9\s-]", "");
            // convert multiple spaces into one space   
            str = Regex.Replace(str, @"\s+", " ").Trim();
            // cut and trim 
            str = str.Substring(Math.Max(0, str.Length - max), Math.Min(str.Length, max)).Trim();
            str = Regex.Replace(str, @"\s", "-"); // hyphens   
            return str;
        }
    }
}
