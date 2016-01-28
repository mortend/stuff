using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Stuff.Format;
using Stuff.Options;

namespace Stuff.Commands
{
    class Upload : Command
    {
        public override string Name
        {
            get { return "upload"; }
        }

        public override string Description
        {
            get { return "Uploads stuff to remote server based on *.stuff-upload files"; }
        }

        public override void Help(IEnumerable<string> args)
        {
            WriteUsage("[options] [directory|file|glob ...]");

            WriteLine("\nAvailable options:");
            WriteRow("--url=URL",          "Remote server for *.zip files");
            WriteRow("--api-token=KEY",    "Sets X-API-Token header [optional]");
            WriteRow("--output-dir=PATH",  "Output directory for *.stuff file [optional]");
        }

        public override void Execute(IEnumerable<string> args)
        {
            string url = null;
            string apiToken = null;
            string outputDir = null;

            var p = new OptionSet
            {
                { "url=", x => url = x },
                { "api-token=", x => apiToken = x },
                { "output-dir=", x => outputDir = x },
            };

            var extra = p.Parse(args);

            if (string.IsNullOrEmpty(url))
                throw new ArgumentException("--url was not specified");

            if (outputDir != null)
                Directory.CreateDirectory(outputDir);

            foreach (var f in extra.GetFiles("*.stuff-upload"))
            {
                var result = new Dictionary<string, string>();
                var sizes = new Dictionary<string, long>();
                var stuffDir = outputDir ?? Path.GetDirectoryName(f);

                foreach (var item in StuffFile.Load(f))
                {
                    using (var web = new WebClient())
                    {
                        var uploadFile = Path.Combine(Path.GetDirectoryName(f), item.Value);
                        Log.WriteLine("upload " + uploadFile.Relative());

                        try
                        {
                            if (apiToken != null)
                                web.Headers.Add("X-API-Token: " + apiToken);

                            var bytes = web.UploadFile(url, uploadFile);
                            var logFile = Path.Combine(stuffDir, item.Value + ".log");
                            File.WriteAllBytes(logFile, bytes);
                            result.Add(item.Key, GetUrl(logFile, bytes));
                            sizes.Add(item.Key, new FileInfo(uploadFile).Length);
                        }
                        catch (Exception e)
                        {
                            throw new Exception(uploadFile.Relative() + ": " + e.Message, e);
                        }
                    }
                }

                var stuffFile = Path.Combine(stuffDir, Path.GetFileNameWithoutExtension(f) + ".stuff");
                Log.Verbose("out " + stuffFile.Relative());

                using (var w = new StreamWriter(stuffFile) { NewLine = "\n" })
                {
                    foreach (var item in result)
                    {
                        var line = "/* " +
                                   ConvertBytesToMegabytes(sizes[item.Key]).ToString("0.00", CultureInfo.InvariantCulture) +
                                   "MB */ " + item.Key.CreateLiteral() + ": " + item.Value.CreateLiteral();
                        Console.WriteLine(line);
                        w.WriteLine(line);
                    }
                }
            }
        }

        string GetUrl(string logFile, byte[] bytes)
        {
            var links = GetLinks(Encoding.UTF8.GetString(bytes));

            switch (links.Count)
            {
                case 1:
                    return links[0];
                case 0:
                    throw new Exception(logFile.Relative() + ": Server did not return a valid URL, please see log file");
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
