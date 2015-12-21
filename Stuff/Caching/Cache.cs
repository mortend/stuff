using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Linq;

namespace Stuff.Caching
{
    public static class Cache
    {
        // Use %TEMP% directory for download cache
        static readonly string _rootDir = Path.Combine(Path.GetTempPath(), "Stuff");
        static readonly string _downloadDir = Path.Combine(_rootDir, "Downloads");
        static readonly string _timestampDir = Path.Combine(_rootDir, "Timestamps");

        static bool _hasCollected;
        public static void AutoCollect()
        {
            if (_hasCollected)
                return;

            _hasCollected = true;
            var timestampFile = Path.Combine(_rootDir, ".gc");

            if (File.Exists(timestampFile))
            {
                var timeWrite = File.GetLastWriteTimeUtc(timestampFile);
                var timeNow = DateTime.UtcNow;

                // Check only once per week to save I/O performance
                if ((timeNow - timeWrite).TotalDays < 7.0)
                    return;

                CollectGarbage();
            }

            if (Directory.Exists(_rootDir))
                File.WriteAllBytes(timestampFile, new byte[0]);
        }

        public static void CollectGarbage(double days = 14.0)
        {
            var hasLog = false;
            foreach (var dir in new[] {
                _rootDir,
                // Old cache directory below
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StuffCache")
            })
            {
                if (!Directory.Exists(dir))
                    continue;

                var downloadDir = Path.Combine(dir, "Downloads");
                var timestampDir = Path.Combine(dir, "Timestamps");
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
                                Log.WriteLine("stuff: Collecting garbage");
                                hasLog = true;
                            }

                            DeleteFile(timestampFile);
                            DeleteFile(downloadFile);
                        }
                    }

                    if (Directory.EnumerateFileSystemEntries(downloadDir).Count() == 0)
                        DeleteDirectory(downloadDir);
                }

                if (Directory.Exists(timestampDir))
                {
                    foreach (var f in Directory.EnumerateFiles(timestampDir))
                        if (!timestamps.Contains(f))
                            DeleteFile(f);

                    if (Directory.EnumerateFileSystemEntries(timestampDir).Count() == 0)
                        DeleteDirectory(timestampDir);
                }
                
                if (Directory.EnumerateDirectories(dir).Count() == 0)
                    DeleteDirectory(dir);
            }
        }

        public static string GetDownloadedName(string url)
        {
            return Path.Combine(_downloadDir, GetUrlCacheName(url));
        }

        public static void UpdateTimestamp(string url)
        {
            var timestampFile = Path.Combine(_timestampDir, GetUrlCacheName(url).Replace('.', '-'));

            // Update timestamp
            if (File.Exists(timestampFile))
                File.WriteAllBytes(timestampFile, new byte[0]);
        }

        public static string GetDownloadedFile(string url)
        {
            var cacheName = GetUrlCacheName(url);
            var timestampFile = Path.Combine(_timestampDir, cacheName.Replace('.', '-'));
            var downloadFile = Path.Combine(_downloadDir, cacheName);

            Directory.CreateDirectory(_downloadDir);
            Directory.CreateDirectory(_timestampDir);

            // Update timestamp
            File.WriteAllBytes(timestampFile, new byte[0]);

            // Early out if cache exists
            if (File.Exists(downloadFile))
                return downloadFile;

            Log.WriteLine("get " + url);

            try
            {
                using (var client = new WebClient())
                    client.DownloadFile(url, downloadFile);
            }
            catch
            {
                DeleteFile(downloadFile);
                throw;
            }

            return downloadFile;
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

        internal static void DeleteFile(string name)
        {
            try
            {
                if (!File.Exists(name))
                    return;

                Log.Verbose("rm " + name.Relative());
                File.Delete(name);
            }
            catch (Exception e)
            {
                Log.Warning("Failed to delete " + name.Relative() + ": " + e.Message);
            }
        }

        internal static void DeleteDirectory(string name)
        {
            try
            {
                if (!Directory.Exists(name))
                    return;

                Log.Verbose("rm -rf " + name.Relative());
                Directory.Delete(name, true);
            }
            catch (Exception e)
            {
                Log.Warning("Failed to delete " + name.Relative() + ": " + e.Message);
            }
        }
    }
}
