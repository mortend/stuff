using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;

namespace Stuff.Core
{
    public static class DownloadCache
    {
        // Use %TEMP% directory for download cache
        static readonly string RootDir = Path.Combine(Path.GetTempPath(), "Stuff");
        static readonly string DownloadDir = Path.Combine(RootDir, "Downloads");
        static readonly string TimestampDir = Path.Combine(RootDir, "Timestamps");
        static readonly int RetryCount = 5;
        static bool _hasCollected;

        public static void AutoCollect()
        {
            if (_hasCollected)
                return;

            _hasCollected = true;
            var timestampFile = Path.Combine(RootDir, ".gc");

            if (File.Exists(timestampFile))
            {
                var timeWrite = File.GetLastWriteTimeUtc(timestampFile);
                var timeNow = DateTime.UtcNow;

                // Check only once per week to save I/O performance
                if ((timeNow - timeWrite).TotalDays < 7.0)
                    return;

                CollectGarbage();
            }

            if (Directory.Exists(RootDir))
                File.WriteAllBytes(timestampFile, new byte[0]);
        }

        public static void CollectGarbage(double days = 14.0)
        {
            if (!Directory.Exists(RootDir))
                return;

            var timestamps = new HashSet<string>();

            if (Directory.Exists(DownloadDir))
            {
                var hasLog = false;
                foreach (var f in Directory.EnumerateFiles(DownloadDir))
                {
                    var cacheName = Path.GetFileName(f);
                    var timestampFile = Path.Combine(TimestampDir, cacheName.Replace('.', '-'));
                    var downloadFile = Path.Combine(DownloadDir, cacheName);

                    using (new FileLock(downloadFile))
                    {
                        if (File.Exists(timestampFile))
                        {
                            timestamps.Add(timestampFile);
                            var timeWrite = File.GetLastWriteTimeUtc(timestampFile);
                            var timeNow = DateTime.UtcNow;

                            if ((timeNow - timeWrite).TotalDays < days)
                                continue;
                        }

                        if (!hasLog)
                        {
                            Log.WriteLine("stuff: Collecting garbage");
                            hasLog = true;
                        }

                        Disk.DeleteFile(timestampFile);
                        Disk.DeleteFile(downloadFile);
                    }
                }

                if (!Directory.EnumerateFileSystemEntries(DownloadDir).Any())
                    Disk.DeleteDirectory(DownloadDir);
            }

            if (Directory.Exists(TimestampDir))
            {
                foreach (var f in Directory.EnumerateFiles(TimestampDir))
                    if (!timestamps.Contains(f))
                        Disk.DeleteFile(f);

                if (!Directory.EnumerateFileSystemEntries(TimestampDir).Any())
                    Disk.DeleteDirectory(TimestampDir);
            }

            if (!Directory.EnumerateDirectories(RootDir).Any())
                Disk.DeleteDirectory(RootDir);
        }

        public static string GetName(string url)
        {
            return Path.Combine(DownloadDir, GetUrlCacheName(url));
        }

        public static void UpdateTimestamp(string url)
        {
            var timestampFile = Path.Combine(TimestampDir, GetUrlCacheName(url).Replace('.', '-'));

            // Update timestamp
            if (!File.Exists(timestampFile))
                return;

            try
            {
                File.WriteAllBytes(timestampFile, new byte[0]);
            }
            catch (IOException)
            {
                // IOException usually means another process is also writing to the file,
                // which is what we want so we don't need to do anything here.
            }
        }

        public static string GetFile(string url)
        {
            var cacheName = GetUrlCacheName(url);
            var timestampFile = Path.Combine(TimestampDir, cacheName.Replace('.', '-'));
            var downloadFile = Path.Combine(DownloadDir, cacheName);

            Disk.CreateDirectory(DownloadDir);
            Disk.CreateDirectory(TimestampDir);

            // Update timestamp
            File.WriteAllBytes(timestampFile, new byte[0]);

            // Early out if cache exists
            if (File.Exists(downloadFile))
                return downloadFile;

            try
            {
                List<WebException> exceptions = new List<WebException>();                    
                for (int i = 0; i < RetryCount; i++)
                {
                    Log.WriteLine(i + ": get " + url);

                    try
                    {
                        using (var client = new WebClient())                    
                            client.DownloadFile(url, downloadFile);
                        return downloadFile;
                    }
                    catch (WebException ex)
                    {
                        exceptions.Add(ex);
                    }

                    System.Threading.Thread.Sleep(2000);
                }
                throw new AggregateException("Made " + RetryCount + " attempts to download " + url + "\nRecieved the following errors:\n\n" +
                    String.Join("\n\n", exceptions.Select(x => x.Message)),
                    exceptions);
            }
            catch
            {
                Disk.DeleteFile(downloadFile);
                throw;
            }
        }

        static string GetUrlCacheName(string url)
        {
            var ext = GetUrlExtension(url);
            var hash = url.GetHashCode();
            return new string(url.Skip(Math.Max(0, url.Length - 75)).ToArray())
                .GenerateSlug(75)
            + hash
            + ext;
        }

        static string GetUrlExtension(string url)
        {
            try
            {
                var ext = Path.GetExtension(url);
                return string.IsNullOrEmpty(ext)
                    ? ".zip"
                    : ext;
            }
            catch
            {
                return ".zip";
            }
        }

        // http://stackoverflow.com/questions/2920744/url-slugify-algorithm-in-c
        public static string GenerateSlug(this string phrase, int max)
        {
            var str = phrase.ToLower();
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
