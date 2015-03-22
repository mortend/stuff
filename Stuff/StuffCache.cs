using System;
using System.Collections.Generic;
using System.IO;
using System.Net;

namespace Stuff
{
    public static class StuffCache
    {
        static readonly string _rootDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StuffCache");
        static readonly string _downloadDir = Path.Combine(_rootDir, "Downloads");
        static readonly string _timestampDir = Path.Combine(_rootDir, "Timestamps");

        public static void CollectGarbage()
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

                        if ((timeNow - timeWrite).TotalDays < 5.0)
                            continue;
                    }

                    Logger.Info("Deleting garbage " + cacheName);
                    TryDeleteFile(timestampFile);
                    TryDeleteFile(downloadFile);
                }
            }

            // Delete old cache directory
            var oldDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StuffCache");

            try
            {
                if (Directory.Exists(oldDir))
                    Directory.Delete(oldDir, true);
            }
            catch (Exception e)
            {
                Logger.Warning("Failed to delete " + oldDir + ": " + e.Message);
            }
        }

        public static string GetDownloadedFile(string url)
        {
            var cacheName = GetUrlCacheName(url);
            var timestampFile = Path.Combine(_timestampDir, cacheName.Replace('.', '-'));
            var downloadFile = Path.Combine(_downloadDir, cacheName);

            Directory.CreateDirectory(_downloadDir);
            Directory.CreateDirectory(_timestampDir);

            using (new FileLock(downloadFile))
            {
                // Update timestamp
                File.WriteAllBytes(timestampFile, new byte[0]);

                // Early out if cache exists
                if (File.Exists(downloadFile))
                    return downloadFile;

                Logger.Info("Downloading " + url);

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
            }
            
            return downloadFile;
        }

        static string GetUrlCacheName(string url)
        {
            var ext = GetUrlExtension(url);
            var hash = url.GetHashCode();
            return url.ShortenUrl(75).GenerateSlug(75) + hash + ext;
        }

        static string GetUrlExtension(string url)
        {
            try
            {
                return Path.GetExtension(url);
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
                Logger.Warning("Failed to delete " + name + ": " + e.Message);
            }
        }
    }
}
