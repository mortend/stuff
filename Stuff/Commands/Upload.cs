using System;
using System.Collections.Generic;
using Stuff.Format;
using Mono.Options;
using System.Linq;
using System.Text;
using System.Net;
using System.IO;
using System.Text.RegularExpressions;
using System.Globalization;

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

            foreach (var f in extra.ResolveFilenames("*.stuff-upload"))
            {
                var stuff = StuffFile.Load(f);
                var result = new Dictionary<string, string>();
                var sizes = new Dictionary<string, long>();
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
                            sizes.Add(item.Key, new FileInfo(uploadFile).Length);
                        }
                        catch (Exception e)
                        {
                            throw new Exception(uploadFile + ": Upload failed: " + e.Message, e);
                        }
                    }
                }

                var stuffFile = Path.Combine(dir, Path.GetFileNameWithoutExtension(f) + ".stuff");
                Log.Info("Writing " + stuffFile);

                using (var w = new StreamWriter(stuffFile))
                {
                    foreach (var item in result)
                    {
                        var line = "/* " +
                                   ConvertBytesToMegabytes(sizes[item.Key]).ToString("0.00", CultureInfo.InvariantCulture) + 
                                   "MB */ " + item.Key.CreateLiteral() + ": " + item.Value.CreateLiteral();

                        Console.WriteLine(line);
                        w.Write(new string(' ', indent));
                        w.Write(line);
                        w.Write('\n');
                    }
                }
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
                // Workaround: verify that result contains "://"
                if (match.Value != null && match.Value.Contains("://"))
                    list.Add(match.Value);
            }
            return list;
        }

        static double ConvertBytesToMegabytes(long bytes)
        {
            return (bytes / 1024f) / 1024f;
        }
    }
}
