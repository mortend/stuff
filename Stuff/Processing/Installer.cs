using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Stuff.Caching;
using Stuff.Format;

namespace Stuff.Processing
{
    public class Installer
    {
        public static bool Install(string filename)
        {
            return new Installer(filename).Install();
        }

        readonly string _stuffFile;
        readonly string _parentDirectory;
        readonly List<Task> _tasks = new List<Task>();
        bool _retval = true;

        Installer(string filename)
        {
            _stuffFile = Path.GetFullPath(filename);
            _parentDirectory = Path.GetDirectoryName(_stuffFile);
        }

        bool Install()
        {
            InstallAsync(_stuffFile);
            Task.WaitAll(_tasks.ToArray());
            return _retval;
        }

        void InstallAsync(string filename)
        {
            try
            {
                foreach (var item in StuffFile.Load(filename))
                    _tasks.Add(Task.Factory.StartNew(() =>
                    {
                        try
                        {
                            InstallItem(item);
                        }
                        catch (Exception e)
                        {
                            Log.Error(filename.Relative() + " (" + item.Key + "): " + e.Message);
                            _retval = false;
                        }
                    }));
            }
            catch (Exception e)
            {
                throw new Exception(filename.Relative() + ": " + e.Message, e);
            }
        }

        void InstallItem(KeyValuePair<string, string> item)
        {
            var targetDir = Path.Combine(_parentDirectory, item.Key.Replace('/', Path.DirectorySeparatorChar));

            // Local override using .stuffignore file, if found then STUFF won't touch your stuff
            if (File.Exists(Path.Combine(targetDir, ".stuffignore")))
            {
                Log.Verbose("skip " + targetDir.Relative() + " (.stuffignore found)");
                return;
            }

            // Support local files too (e.g.: from *.stuff-upload files)
            var localFile = Path.Combine(_parentDirectory, item.Value);
            var file = File.Exists(localFile) ? localFile : Cache.GetDownloadedFile(item.Value);

            using (new FileLock(targetDir))
            {
                if (Directory.Exists(targetDir) && IsItemUpToDate(item))
                {
                    Log.Verbose("skip " + targetDir.Relative() + " (up-to-date)");
                    return;
                }

                Log.WriteLine("unpack " + targetDir.Relative());

                TryDeleteDir(targetDir);
                Directory.CreateDirectory(targetDir);

                try
                {
                    ExtractToDirectory(file, targetDir);
                }
                catch
                {
                    // Delete everything on error
                    TryDeleteFile(file);
                    TryDeleteDir(targetDir);
                    throw;
                }

                UpdateItemState(item);
            }

            // Recurse: Follow *.stuff files found in the downloads top directory
            foreach (var f in Directory.EnumerateFiles(targetDir, "*.stuff", SearchOption.TopDirectoryOnly))
                if (!File.Exists(Path.Combine(_parentDirectory, Path.GetFileName(f))))
                    InstallAsync(f);
        }

        void ExtractToDirectory(string file, string targetDir)
        {
            if (PlatformDetection.IsWindows)
                ZipFile.ExtractToDirectory(file, targetDir);
            else // Use system unzip command to preserve file permissions and links (That did not work as wanted in mono)
                SystemCommands.unzip(file, "-d", targetDir);
        }

        void TryDeleteFile(string name)
        {
            try
            {
                if (File.Exists(name))
                    File.Delete(name);
            }
            catch (Exception e)
            {
                Log.Warning("Failed to delete " + name.Relative() + ": " + e.Message);
            }
        }

        void TryDeleteDir(string name)
        {
            try
            {
                if (Directory.Exists(name))
                    Directory.Delete(name, true);
            }
            catch (Exception e)
            {
                Log.Warning("Failed to delete " + name.Relative() + ": " + e.Message);
            }
        }

        bool IsItemUpToDate(KeyValuePair<string, string> item)
        {
            var itemFile = Path.Combine(_parentDirectory, ".stuff", item.Key.Replace('/', Path.DirectorySeparatorChar));
            return File.Exists(itemFile) && File.ReadAllText(itemFile) == item.Value;
        }

        void UpdateItemState(KeyValuePair<string, string> item)
        {
            var itemFile = Path.Combine(_parentDirectory, ".stuff", item.Key.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(itemFile));
            File.WriteAllText(itemFile, item.Value);
        }
    }
}
