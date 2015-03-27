using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Threading.Tasks;
using System.Net;
using System.Text;
using Stuff.Json;

namespace Stuff
{
    public class StuffProcessor : IDisposable
    {
        public static bool ProcessFile(string filename)
        {
            using (var stuff = new StuffProcessor( filename))
                return stuff.Process();
        }

        readonly FileLock _lock;
        readonly string _stuffFile;
        readonly string _stateFile;
        readonly string _parentDirectory;
        readonly Dictionary<string, string> _stuff;
        readonly Dictionary<string, string> _state;
        bool _dirty;

        StuffProcessor(string filename)
        {
            _stuffFile = Path.GetFullPath(filename);
            _parentDirectory = Path.GetDirectoryName(_stuffFile);
            _stateFile = Path.Combine(_parentDirectory, ".stuff", Path.GetFileName(_stuffFile) + "state");
            _lock = new FileLock(_stuffFile);

            try
            {
                _stuff = LoadStuff(_stuffFile);
                _state = LoadState(_stateFile);
            }
            catch (Exception e)
            {
                throw new Exception(_stuffFile + ": " + e, e);
            }
        }

        public void Dispose()
        {
            _lock.Dispose();
        }

        bool Process()
        {
            var retval = true;
            var tasks = new List<Task>();

            foreach (var item in _stuff)
                tasks.Add(Task.Factory.StartNew(() =>
                    {
                        try
                        {
                            ProcessItem(item);
                        }
                        catch (Exception e)
                        {
                            Logger.Error(_stuffFile + " (" + item.Key + "): " + e);
                            retval = false;
                        }
                    }));

            Task.WaitAll(tasks.ToArray());

            if (_dirty)
                SaveState(_state, _stateFile);

            return retval;
        }

        void ProcessItem(KeyValuePair<string, string> item)
        {
            var targetDir = Path.Combine(_parentDirectory, item.Key.Replace('/', Path.DirectorySeparatorChar));

            // Local override using .stuffignore file, if found then STUFF won't touch your stuff.
            if (File.Exists(Path.Combine(targetDir, ".stuffignore")))
            {
                Logger.Info("Skipping " + targetDir + ": .stuffignore found");
                return;
            }

            if (Directory.Exists(targetDir) && HasValidState(item))
            {
                Logger.Info("Skipping " + targetDir + ": Up-to-date");
                return;
            }

            var file = StuffCache.GetDownloadedFile(item.Value);

            Logger.Info("Extracting " + targetDir);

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

            UpdateState(item);

            // Recurse: Follow *.stuff files found in the downloads top directory
            foreach (var f in Directory.EnumerateFiles(targetDir, "*.stuff", SearchOption.TopDirectoryOnly))
                if (!File.Exists(Path.Combine(_parentDirectory, Path.GetFileName(f))))
                    foreach (var e in LoadStuff(f))
                        ProcessItem(e);
        }

        void ExtractToDirectory(string file, string targetDir)
        {
            if (PlatformDetection.IsWindows)
            {
                ZipFile.ExtractToDirectory(file, targetDir);
            }
            else
            {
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
                    Logger.Error(sb.ToString());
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
                Logger.Warning("Failed to delete " + name + ": " + e.Message);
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
                Logger.Warning("Failed to delete " + name + ": " + e.Message);
            }
        }

        bool HasValidState(KeyValuePair<string, string> item)
        {
            string cachedUrl;
            return _state.TryGetValue(item.Key, out cachedUrl) && cachedUrl == item.Value;
        }

        void UpdateState(KeyValuePair<string, string> item)
        {
            _state[item.Key] = item.Value;
            _dirty = true;
        }

        static Dictionary<string, string> LoadStuff(string filename)
        {
            return IfJson.Parse(File.ReadAllText(filename));
        }

        static Dictionary<string, string> LoadState(string filename)
        {
            try
            {
                if (File.Exists(filename))
                    return JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(filename));
            }
            catch (Exception e)
            {
                Logger.Warning("Failed to load " + filename + ": " + e.Message);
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
                Logger.Error("Failed to save " + filename + ": " + e.Message);
            }
        }
    }
}
