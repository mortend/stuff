using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Stuff.IfJson;

namespace Stuff.Processing
{
    public class Packer
    {
        Dictionary<string, string> _result = new Dictionary<string, string>();

        public string Name;
        public string OptionalSuffix;
        public string OutputDirectory;
        public bool Modular;

        public void Pack(string inputDirectory)
        {
            if (string.IsNullOrEmpty(Name))
                throw new Exception("Invalid name '" + Name + "'");

            if (string.IsNullOrEmpty(inputDirectory) ||
                !Directory.Exists(inputDirectory))
                throw new Exception("Invalid input directory '" + inputDirectory + "'");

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
            _result.SaveAsJson(uploadFile);
        }

        void Pack(string key, string package, string directory)
        {
            var name = package + OptionalSuffix + ".zip";
            _result.Add(key.Replace('\\', '/'), name);

            var zipFile = Path.Combine(OutputDirectory, name);

            if (File.Exists(zipFile))
                File.Delete(zipFile);
            
            Log.Info("Packing " + zipFile);
            ZipFile.CreateFromDirectory(directory, zipFile);
        }
    }
}
