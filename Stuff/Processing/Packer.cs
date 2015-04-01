using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Stuff.Format;

namespace Stuff.Processing
{
    public class Packer
    {
        Dictionary<string, string> _result = new Dictionary<string, string>();

        public string Name;
        public string OptionalSuffix;
        public string OutputDirectory;
        public string InstallDirectory;
        public bool Modular;

        public void Pack(string inputDirectory)
        {
            if (string.IsNullOrEmpty(inputDirectory) || !Directory.Exists(inputDirectory))
                throw new Exception("Invalid input directory: " + inputDirectory);

            inputDirectory = Path.GetFullPath(inputDirectory);
            OutputDirectory = !string.IsNullOrEmpty(OutputDirectory) 
                ? Path.GetFullPath(OutputDirectory)
                : inputDirectory;

            Directory.CreateDirectory(OutputDirectory);

            if (!Modular)
            {
                Pack(Name, Name, inputDirectory);
            }
            else
            {
                foreach (var f in Directory.EnumerateFiles(inputDirectory, "*.stuff-pack", SearchOption.AllDirectories))
                {
                    var package = Path.GetFileNameWithoutExtension(f);
                    var dir = Path.GetDirectoryName(f);

                    if (dir == inputDirectory)
                        throw new Exception("Invalid *.stuff-pack found in root directory");

                    File.Delete(f);
                    Pack(dir.Substring(inputDirectory.Length + 1), package, dir);
                }

                if (_result.Count == 0)
                    throw new Exception("No *.stuff-pack files found in " + inputDirectory);
            }

            var uploadFile = Path.Combine(OutputDirectory, Name + ".stuff-upload");
            Log.Info("Writing " + uploadFile);
            _result.SaveStuff(uploadFile);
        }

        void Pack(string key, string package, string directory)
        {
            if (!string.IsNullOrEmpty(InstallDirectory))
                key = Path.Combine(InstallDirectory, key);

            var name = package + OptionalSuffix + ".zip";
            _result.Add(key.Replace('\\', '/'), name);

            var zipFile = Path.Combine(OutputDirectory, name);

            if (File.Exists(zipFile))
                File.Delete(zipFile);
            
            Log.Info("Packing " + zipFile);
            CreateFromDirectory(directory, zipFile);
        }

        void CreateFromDirectory(string directory, string zipFile)
        {
            if (PlatformDetection.IsWindows) 
            {
                ZipFile.CreateFromDirectory(directory, zipFile);
            }
            else 
            {
                // Find duplicate files and replace with symlinks to save space
                ReplaceDuplicateFilesWithSymlinks(directory);

                var oldPwd = Directory.GetCurrentDirectory();
                Directory.SetCurrentDirectory(directory);

                try
                {
                    // Use system zip command to preserve file permissions and links
                    SystemCommands.Run("zip", "-r", "--symlinks", zipFile, ".");
                }
                finally
                {
                    Directory.SetCurrentDirectory(oldPwd);
                }
            }
        }

        void ReplaceDuplicateFilesWithSymlinks(string dir, int depth = 0)
        {
            var oldPwd = Directory.GetCurrentDirectory();
            Directory.SetCurrentDirectory(dir);

            try
            {
                foreach (var e in Directory.EnumerateFileSystemEntries(".")) 
                {
                    var f = Path.GetFileName(e);

                    if (Directory.Exists (f)) 
                    {
                        ReplaceDuplicateFilesWithSymlinks(f, depth + 1);
                    } 
                    else if (depth > 0) 
                    {
                        var p = f;
                        var fi = new FileInfo(f);

                        for (int i = 0; i < depth; i++) 
                        {
                            p = Path.Combine ("..", p);
                            var pi = new FileInfo(p);

                            if (pi.Exists && pi.Length == fi.Length) 
                            {
                                Log.Info("Symlink " + Path.GetFullPath(f) + " -> " + p);
                                SystemCommands.Run ("ln", "-sf", p, f);
                                break;
                            }
                        }
                    }
                }
            }
            finally 
            {
                Directory.SetCurrentDirectory(oldPwd);
            }
        }
    }
}
