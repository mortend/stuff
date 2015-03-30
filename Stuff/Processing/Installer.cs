using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using System.Text;
using Stuff.Caching;
using Stuff.IfJson;

namespace Stuff.Processing
{
    public class Installer : IDisposable
    {
        readonly FileLock _lock;
        readonly string _stuffFile;
        readonly string _stateFile;
        readonly string _parentDirectory;
        readonly Dictionary<string, string> _state;
        readonly List<Task> _tasks = new List<Task>();
        bool _retval = true;
        bool _dirty;

        public Installer(string filename)
        {
            _stuffFile = Path.GetFullPath(filename);
            _parentDirectory = Path.GetDirectoryName(_stuffFile);
            _stateFile = Path.Combine(_parentDirectory, ".stuff", Path.GetFileName(_stuffFile) + "-state");
            _lock = new FileLock(_stuffFile);
            _state = LoadState(_stateFile);
        }

        public void Dispose()
        {
            _lock.Dispose();
        }

        public bool Install()
        {
            InstallAsync(_stuffFile);
            Task.WaitAll(_tasks.ToArray());

            if (_dirty)
                SaveState(_state, _stateFile);

            return _retval;
        }

        void InstallAsync(string filename)
        {
            try
            {
                foreach (var item in IfObject.Load(filename))
                    _tasks.Add(Task.Factory.StartNew(() =>
                    {
                        try
                        {
                            InstallItem(item);
                        }
                        catch (Exception e)
                        {
                            Log.Error(filename + " (" + item.Key + "): " + e.Message);
                            _retval = false;
                        }
                    }));
            }
            catch (Exception e)
            {
                throw new Exception(filename + ": " + e.Message, e);
            }
        }

        void InstallItem(KeyValuePair<string, string> item)
        {
            var targetDir = Path.Combine(_parentDirectory, item.Key.Replace('/', Path.DirectorySeparatorChar));

            if (IsItemUpToDate(item) && Directory.Exists(targetDir))
            {
                Log.Info("Skipping " + targetDir + ": Up-to-date");
                return;
            }

            // Local override using .stuffignore file, if found then STUFF won't touch your stuff
            if (File.Exists(Path.Combine(targetDir, ".stuffignore")))
            {
                Log.Info("Skipping " + targetDir + ": .stuffignore found");
                return;
            }

            // Support local files too (e.g.: from .stuff-upload files)
            var localFile = Path.Combine(_parentDirectory, item.Value);
            var file = File.Exists(localFile) ? localFile : Cache.GetDownloadedFile(item.Value);

            Log.Info("Extracting " + targetDir);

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

            // Recurse: Follow *.stuff files found in the downloads top directory
            foreach (var f in Directory.EnumerateFiles(targetDir, "*.stuff", SearchOption.TopDirectoryOnly))
                if (!File.Exists(Path.Combine(_parentDirectory, Path.GetFileName(f))))
                    InstallAsync(f);
        }

        void ExtractToDirectory(string file, string targetDir)
        {
            if (PlatformDetection.IsWindows)
            {
                ZipFile.ExtractToDirectory(file, targetDir);
            }
            else
            {
                // Use system unzip command to preserve file permissions and links (That did not work as wanted in mono)
                var sb = new StringBuilder();
                var proc = new Process {
                    StartInfo = new ProcessStartInfo {
                        FileName = "unzip",
                        Arguments = file + " -d " + targetDir,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                    }
                };
                proc.OutputDataReceived += (sender, args) => { sb.AppendLine(args.Data);};
                proc.ErrorDataReceived += (sender, args) => { sb.AppendLine(args.Data);};
                proc.Start();
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
                proc.WaitForExit();
                if (proc.ExitCode != 0)
                {
                    Log.Error(sb.ToString());
                    throw new Exception("unzip failed with exit code " + proc.ExitCode);
                }
            }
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
                Log.Warning("Failed to delete " + name + ": " + e.Message);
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
                Log.Warning("Failed to delete " + name + ": " + e.Message);
            }
        }

        bool IsItemUpToDate(KeyValuePair<string, string> item)
        {
            string cachedUrl;
            return _state.TryGetValue(item.Key, out cachedUrl) && cachedUrl == item.Value;
        }

        void UpdateItemState(KeyValuePair<string, string> item)
        {
            _state[item.Key] = item.Value;
            _dirty = true;
        }

        static Dictionary<string, string> LoadState(string filename)
        {
            try
            {
                if (File.Exists(filename))
                    return IfObject.Load(filename);
            }
            catch (Exception e)
            {
                Log.Warning("Failed to load " + filename + ": " + e.Message);
            }

            return new Dictionary<string, string>();
        }

        static void SaveState(Dictionary<string, string> cache, string filename)
        {
            try
            {
                cache.SaveAsJson(filename);
            }
            catch (Exception e)
            {
                Log.Error("Failed to save " + filename + ": " + e.Message);
            }
        }
    }
}
