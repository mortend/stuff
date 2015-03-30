using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Text;
using Stuff.Caching;
using Stuff.IfJson;
using Stuff.IfJson.Json;

namespace Stuff.Processing
{
    public class Installer : IDisposable
    {
        public static bool InstallStuff(string filename)
        {
            using (var stuff = new Installer(filename))
                return stuff.Install();
        }

        readonly FileLock _lock;
        readonly string _stuffFile;
        readonly string _stateFile;
        readonly string _parentDirectory;
        readonly Dictionary<string, string> _stuff;
        readonly Dictionary<string, string> _state;
        readonly List<Task> _tasks = new List<Task>();
        bool _retval = true;
        bool _dirty;

        Installer(string filename)
        {
            _stuffFile = Path.GetFullPath(filename);
            _parentDirectory = Path.GetDirectoryName(_stuffFile);
            _stateFile = Path.Combine(_parentDirectory, ".stuff", Path.GetFileName(_stuffFile) + "state");

            try
            {
                _lock = new FileLock(_stuffFile);
                _stuff = IfObject.Load(_stuffFile);
                _state = LoadState(_stateFile);
            }
            catch (Exception e)
            {
                throw new Exception(_stuffFile + ": " + e, e);
            }
        }

        void IDisposable.Dispose()
        {
            _lock.Dispose();
        }

        bool Install()
        {
            foreach (var item in _stuff)
                InstallItemAsync(item);

            Task.WaitAll(_tasks.ToArray());

            if (_dirty)
                SaveState(_state, _stateFile);

            return _retval;
        }

        void InstallItemAsync(KeyValuePair<string, string> item)
        {
            _tasks.Add(Task.Factory.StartNew(() =>
            {
                try
                {
                    InstallItemInternal(item);
                }
                catch (Exception e)
                {
                    Log.Error(_stuffFile + " (" + item.Key + "): " + e.Message);
                    _retval = false;
                }
            }));
        }

        void InstallItemInternal(KeyValuePair<string, string> item)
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

            var file = Cache.GetDownloadedFile(item.Value);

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
                    foreach (var e in IfObject.Load(f))
                        InstallItemAsync(e);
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
                Directory.CreateDirectory(Path.GetDirectoryName(filename));
                File.WriteAllText(filename, JsonConvert.SerializeObject(cache, Formatting.Indented));
            }
            catch (Exception e)
            {
                Log.Error("Failed to save " + filename + ": " + e.Message);
            }
        }
    }
}
