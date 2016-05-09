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
        // Use '%TEMP%/.stuff' for download cache
        static readonly string StuffDirectory = Path.Combine(Path.GetTempPath(), ".stuff");
        static bool _hasCollected;

        public static void AutoCollect()
        {
            if (_hasCollected)
                return;

            _hasCollected = true;
            var timestampFile = Path.Combine(StuffDirectory, ".gc");

            if (File.Exists(timestampFile))
            {
                // Check only once per week to save I/O performance
                var timeWrite = File.GetLastWriteTimeUtc(timestampFile);
                var timeNow = DateTime.UtcNow;
                if ((timeNow - timeWrite).TotalDays < 7.0)
                    return;

                CollectGarbage();
            }

            if (Directory.Exists(StuffDirectory))
                File.WriteAllBytes(timestampFile, new byte[0]);
        }

        public static void CollectGarbage(double days = 14.0)
        {
            var hasLog = CollectGarbageOld(days);

            if (!Directory.Exists(StuffDirectory))
                return;

            foreach (var f in Directory.EnumerateFiles(StuffDirectory))
            {
                // Skip .gc and *.lock files
                if (Path.GetFileName(f) == ".gc" ||
                    Path.GetExtension(f) == ".lock")
                    continue;

                using (new FileLock(f))
                {
                    var timeWrite = File.GetLastWriteTimeUtc(f);
                    var timeNow = DateTime.UtcNow;
                    if ((timeNow - timeWrite).TotalDays < days)
                        continue;

                    if (!hasLog)
                    {
                        Log.WriteLine(ConsoleColor.Blue, "stuff: Collecting garbage");
                        hasLog = true;
                    }

                    Disk.DeleteFile(f);
                }
            }
        }

        static bool CollectGarbageOld(double days)
        {
            var rootDir = Path.Combine(Path.GetTempPath(), "Stuff");
            var downloadDir = Path.Combine(rootDir, "Downloads");
            var timestampDir = Path.Combine(rootDir, "Timestamps");

            if (!Directory.Exists(rootDir))
                return false;

            var hasLog = false;
            var timestamps = new HashSet<string>();

            if (Directory.Exists(downloadDir))
            {
                foreach (var f in Directory.EnumerateFiles(downloadDir))
                {
                    var cacheName = Path.GetFileName(f);
                    var timestampFile = Path.Combine(timestampDir, cacheName.Replace('.', '-'));
                    var downloadFile = Path.Combine(downloadDir, cacheName);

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
                            Log.WriteLine(ConsoleColor.Blue, "stuff: Collecting garbage");
                            hasLog = true;
                        }

                        Disk.DeleteFile(timestampFile);
                        Disk.DeleteFile(downloadFile);
                    }
                }

                if (!Directory.EnumerateFileSystemEntries(downloadDir).Any())
                    Disk.DeleteDirectory(downloadDir);
            }

            if (Directory.Exists(timestampDir))
            {
                foreach (var f in Directory.EnumerateFiles(timestampDir))
                    if (!timestamps.Contains(f))
                        Disk.DeleteFile(f);

                if (!Directory.EnumerateFileSystemEntries(timestampDir).Any())
                    Disk.DeleteDirectory(timestampDir);
            }

            if (!Directory.EnumerateDirectories(rootDir).Any())
                Disk.DeleteDirectory(rootDir);

            return hasLog;
        }

        public static string GetFile(string url)
        {
            var file = GetName(url);
            
            // Early out if cache exists
            if (File.Exists(file))
            {
                Disk.TouchFile(file);
                return file;
            }

            Log.WriteLine(ConsoleColor.Blue, "stuff: GET " + url);
            Disk.CreateDirectory(StuffDirectory);

            try
            {
                using (var client = new WebClient())
                    client.DownloadFile(url, file);
            }
            catch
            {
                Disk.DeleteFile(file);
                throw;
            }

            return file;
        }

        public static string GetName(string url)
        {
            return Path.Combine(StuffDirectory, GetUrlFilename(url));
        }

        public static void UpdateTimestamp(string url)
        {
            Disk.TouchFile(GetName(url));
        }

        static string GetUrlFilename(string url)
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
            var str = phrase.ToLowerInvariant();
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
