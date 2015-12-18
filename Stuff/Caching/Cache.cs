using System;
using System.IO;
using System.Net;
using System.Linq;

namespace Stuff.Caching
{
    public static class Cache
    {
        static readonly string _rootDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StuffCache");
        static readonly string _downloadDir = Path.Combine(_rootDir, "Downloads");
        static readonly string _timestampDir = Path.Combine(_rootDir, "Timestamps");

        public static void CollectGarbage(double days)
        {
            if (!Directory.Exists(_downloadDir))
                return;

            foreach (var f in Directory.EnumerateFiles(_downloadDir))
            {
                var cacheName = Path.GetFileName(f);
                var timestampFile = Path.Combine(_timestampDir, cacheName.Replace('.', '-'));
                var downloadFile = Path.Combine(_downloadDir, cacheName);

                using (new FileLock(downloadFile))
                {
                    if (File.Exists(timestampFile))
                    {
                        var timeWrite = File.GetLastWriteTimeUtc(timestampFile);
                        var timeNow = DateTime.UtcNow;

                        if ((timeNow - timeWrite).TotalDays < days)
                            continue;
                    }

                    Log.WriteLine("rm " + cacheName.Relative());
                    TryDeleteFile(timestampFile);
                    TryDeleteFile(downloadFile);
                }
            }
        }

        public static string GetDownloadedName(string url)
        {
            return Path.Combine(_downloadDir, GetUrlCacheName(url));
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

            Log.WriteLine("download " + url);

            try
            {
                using (var client = new WebClient())
                    client.DownloadFile(url, downloadFile);
            }
            catch
            {
                TryDeleteFile(downloadFile);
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

        static void TryDeleteFile(string name)
        {
            try
            {
                if (File.Exists(name))
                    File.Delete(name);
            }
            catch (Exception e)
            {
                Log.Warning("Failed to delete " + name + ": " + e.Message);
            }
        }
    }
}
