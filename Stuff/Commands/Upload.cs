using System;
using System.Collections.Generic;
using Stuff.Format;
using Mono.Options;
using System.Linq;
using System.Text;
using System.Net;
using System.IO;
using System.Text.RegularExpressions;

namespace Stuff.Commands
{
    class Upload : Command
    {
        public Upload()
            : base("upload", "Uploads stuff to remote server based on *.stuff-upload files")
        {
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteIntro("[options] <directory/file/glob> ...");

            ItemWidth = 15;
            WriteLine("\nAvailable options:");
            WriteItem("--url=", "Remote server for *.zip files");
            WriteItem("--output-dir=", "Output directory for *.stuff file (optional)");
            WriteItem("--indent=", "Number of spaces for indentation in resulting *.stuff file (optional)");
        }

        public override void Execute(IEnumerable<string> args)
        {
            string url = null;
            string outputDir = null;
            int indent = 0;

            var p = new OptionSet
            {
                { "url=", x => url = x },
                { "output-dir=", x => outputDir = x },
                { "indent=", x => indent = int.Parse(x) },
            };

            var extra = p.Parse(args);

            if (string.IsNullOrEmpty(url))
                throw new Exception("--url= not specified");

            if (outputDir != null)
                Directory.CreateDirectory(outputDir);

            foreach (var f in ResolveFilenames(extra, "*.stuff-upload"))
            {
                var stuff = StuffFile.Load(f);
                var result = new Dictionary<string, string>();
                var dir = outputDir ?? Path.GetDirectoryName(f);

                foreach (var item in stuff)
                {
                    using (var web = new WebClient())
                    {
                        var uploadFile = Path.Combine(Path.GetDirectoryName(f), item.Value);
                        Log.Info("Uploading " + uploadFile);

                        try
                        {
                            var bytes = web.UploadFile(url, uploadFile);
                            var logFile = Path.Combine(dir, item.Value + ".log");
                            File.WriteAllBytes(logFile, bytes);
                            result.Add(item.Key, ResolveUrl(logFile, bytes));
                        }
                        catch (Exception e)
                        {
                            throw new Exception(uploadFile + ": Upload failed: " + e.Message, e);
                        }
                    }
                }

                var stuffFile = Path.Combine(dir, Path.GetFileNameWithoutExtension(f) + ".stuff");
                Log.Info("Writing " + stuffFile);
                result.SaveStuff(stuffFile, new string(' ', indent));
            }
        }

        string ResolveUrl(string logFile, byte[] bytes)
        {
            var links = GetLinks(Encoding.UTF8.GetString(bytes));

            switch (links.Count)
            {
                case 1:
                    return links[0];
                case 0:
                    throw new Exception(logFile + ": Server did not return a valid URL, please see log file");
                default:
                    Log.Warning(logFile + ": Server returned more than one URL, please see log file");
                    return links[0];
            }
        }

        // http://stackoverflow.com/questions/9125016/get-url-from-a-text
        List<string> GetLinks(string message)
        {
            List<string> list = new List<string>();
            Regex urlRx = new Regex(@"((https?|ftp|file)\://|www.)[A-Za-z0-9\.\-]+(/[A-Za-z0-9\?\&\=;\+!'\(\)\*\-\._~%]*)*", RegexOptions.IgnoreCase);

            MatchCollection matches = urlRx.Matches(message);
            foreach (Match match in matches)
            {
                list.Add(match.Value);
            }
            return list;
        }

    }
}
