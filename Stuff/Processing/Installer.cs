using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using Stuff.Caching;
using Stuff.Format;

namespace Stuff.Processing
{
    public class Installer
    {
        public static bool Install(string filename, StuffFlags flags = 0, IEnumerable<string> optionalVars = null)
        {
            return new Installer(filename, flags, optionalVars).Install();
        }

        public static bool IsUpToDate(string filename, StuffFlags flags = 0, IEnumerable<string> optionalVars = null)
        {
            var parentDir = Path.GetDirectoryName(filename);

            foreach (var item in StuffFile.Load(filename, flags, optionalVars))
            {
                var itemKey = item.Key.Replace('/', Path.DirectorySeparatorChar);
                var itemFile = Path.Combine(parentDir, ".stuff", itemKey);
                var targetDir = Path.Combine(parentDir, itemKey);

                if (!File.Exists(Path.Combine(targetDir, ".stuffignore")) ||
                    !Directory.Exists(targetDir) || !File.Exists(itemFile) ||
                    File.ReadAllText(itemFile) != item.Value)
                    return false;
            }

            return true;
        }

        readonly string _stuffFile;
        readonly string _parentDirectory;
        readonly StuffFlags _flags;
        readonly IEnumerable<string> _optionalVars;
        readonly List<Task> _tasks = new List<Task>();
        bool _retval = true;

        Installer(string filename, StuffFlags flags, IEnumerable<string> optionalVars)
        {
            _stuffFile = Path.GetFullPath(filename);
            _parentDirectory = Path.GetDirectoryName(_stuffFile);
            _flags = flags;
            _optionalVars = optionalVars;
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
                foreach (var item in StuffFile.Load(filename, _flags, _optionalVars))
                    _tasks.Add(Task.Factory.StartNew(
                        () =>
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
            var itemKey = item.Key.Replace('/', Path.DirectorySeparatorChar);
            var itemFile = Path.Combine(_parentDirectory, ".stuff", itemKey);
            var targetDir = Path.Combine(_parentDirectory, itemKey);

            if (IsItemUpToDate(targetDir, itemFile, item.Value))
                return;

            var components = itemKey.Split(Path.DirectorySeparatorChar);

            if (components.Contains(".") || components.Contains(".."))
                throw new FormatException(item.Key + ": '.' or '..' are not valid in directory names");

            using (new FileLock(targetDir, Cache.GetDownloadedName(item.Value)))
            {
                if (IsItemUpToDate(targetDir, itemFile, item.Value))
                    return;

                for (int tries = 0; ; tries++)
                {
                    // Support local files too (e.g.: from *.stuff-upload files)
                    var localFile = Path.Combine(_parentDirectory, item.Value);
                    var file = File.Exists(localFile)
                        ? localFile
                        : Cache.GetDownloadedFile(item.Value);

                    Log.WriteLine("extract " + targetDir.Relative());

                    TryDeleteDir(targetDir);
                    Directory.CreateDirectory(targetDir);

                    try
                    {
                        ExtractToDirectory(file, targetDir);
                        UpdateItemState(itemFile, item.Value);
                        return;
                    }
                    catch
                    {
                        // Delete everything on error
                        if (file != localFile)
                            TryDeleteFile(file);
                        TryDeleteFile(itemFile);
                        TryDeleteDir(targetDir);

                        // Redownload, and try just one more time to be sure
                        // This fixes the problem if the cached zip was corrupt
                        if (tries == 0 && file != localFile)
                            continue;

                        throw;
                    }
                }
            }
        }

        void ExtractToDirectory(string file, string targetDir)
        {
            if (PlatformDetection.IsWindows)
                ZipFile.ExtractToDirectory(file, targetDir);
            else // Use system unzip command to preserve file permissions and links (That did not work as wanted in mono)
                SystemCommands.unzip(file, "-d", targetDir);
        }

        bool IsItemUpToDate(string targetDir, string itemFile, string itemValue)
        {
            // Local override using .stuffignore file, if found then STUFF won't touch your stuff
            if (File.Exists(Path.Combine(targetDir, ".stuffignore")))
            {
                Log.Verbose("skip " + targetDir.Relative() + " (.stuffignore found)");
                return true;
            }
            
            if (!_flags.HasFlag(StuffFlags.Force) &&
                Directory.Exists(targetDir) && File.Exists(itemFile) && 
                File.ReadAllText(itemFile) == itemValue)
            {
                Log.Verbose("skip " + targetDir.Relative() + " (up-to-date)");
                return true;
            }

            return false;
        }

        void UpdateItemState(string itemFile, string itemValue)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(itemFile));
            File.WriteAllText(itemFile, itemValue);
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
    }
}
