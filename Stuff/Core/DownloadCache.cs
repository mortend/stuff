using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading;

namespace Stuff.Core
{
    public static class DownloadCache
    {
        // Use '%TEMP%/.stuff' for download cache
        static readonly string StuffDirectory = Path.Combine(Path.GetTempPath(), ".stuff");
        static readonly string ShareDirectory = Environment.GetEnvironmentVariable("STUFF_SHARE") ?? "";
        static readonly bool HasShare = !string.IsNullOrEmpty(ShareDirectory) && Directory.Exists(ShareDirectory);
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

        public static void CollectShare(double days)
        {
            if (!HasShare)
                throw new InvalidOperationException("Invalid STUFF_SHARE");

            CollectGarbage(false, ShareDirectory, days);
        }

        public static void CollectGarbage(double days = 14.0)
        {
            var hasLog = CollectGarbageOld(days);
            CollectGarbage(hasLog, StuffDirectory, days);
        }

        static void CollectGarbage(bool hasLog, string dir, double days = 14.0)
        {
            if (!Directory.Exists(dir))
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
                    var cacheName = Path.GetFileName(f) ?? "null";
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

        public static string GetFile(string url, bool skipShare = false)
        {
            var dst = GetFileName(url);
            
            // 1) Early out if the file exists locally
            if (File.Exists(dst))
            {
                Disk.TouchFile(dst);
                return dst;
            }
            
            Disk.CreateDirectory(StuffDirectory);

            // 2) Try to copy the file from STUFF_SHARE
            var src = GetShareName(url);

            if (!skipShare && HasShare && File.Exists(src))
            {
                try
                {
                    File.Copy(src, dst, true);
                    Disk.TouchFile(dst);
                    Disk.TouchFile(src);
                    return dst;
                }
                catch (Exception e)
                {
                    Log.Warning("Failed to copy from STUFF_SHARE: " + e.Message);
                }
            }

            try
            {
                // Use a set to avoid repeating errors
                var errors = new HashSet<string>();

                for (int tries = 0;; tries++)
                {
                    // 3) Download the file from URL
                    Log.WriteLine(ConsoleColor.Blue, "stuff: GET " + url + (
                            tries > 0
                                ? " (" + tries + "...)"
                                : null
                        ));

                    try
                    {
                        using (var client = new WebClient())
                            client.DownloadFile(url, dst);
                        return dst;
                    }
                    catch (Exception e)
                    {
                        // Fail the 10th time, or unless WebException
                        if (tries >= 10 || !(e is WebException))
                        {
                            // Print previous errors, before rethrowing
                            foreach (var s in errors)
                                Log.Error(s);
                            throw;
                        }

                        errors.Add(e.Message);
                        Thread.Sleep(500);
                    }
                }
            }
            catch
            {
                Disk.DeleteFile(dst);
                throw;
            }
        }

        public static void UpdateShare(string url)
        {
            if (!HasShare)
                return;

            // Use a temporary file to avoid other clients reading the file we are copying
            var src = GetFileName(url);
            var dst = GetShareName(url);
            var tmp = dst + "-" + new Random().Next(4096);

            try
            {
                File.Copy(src, tmp, true);
                Disk.DeleteFile(dst);
                File.Move(tmp, dst);
            }
            catch (Exception e)
            {
                Log.Warning("Failed to copy to STUFF_SHARE: " + e.Message);
            }
            finally
            {
                Disk.DeleteFile(tmp);
            }
        }

        public static void UpdateTimestamp(string url)
        {
            Disk.TouchFile(GetFileName(url));
        }

        public static string GetFileName(string url)
        {
            return Path.Combine(StuffDirectory, GetUrlBasename(url));
        }

        public static string GetShareName(string url)
        {
            return Path.Combine(ShareDirectory, GetUrlBasename(url));
        }

        static string GetUrlBasename(string url)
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
