using System;
using System.IO;

namespace Stuff
{
    public static class Disk
    {
        public static void CreateDirectory(string path)
        {
            if (path.Length > 1 && !Directory.Exists(path))
            {
                CreateDirectory(Path.GetDirectoryName(path));
                Log.Verbose("mkdir " + path.Relative());
                var di = Directory.CreateDirectory(path);

                // Hide directory when starts with a dot
                if (di.Name.Length > 0 && di.Name[0] == '.')
                    di.Attributes |= FileAttributes.Hidden;
            }
        }

        public static void DeleteFile(string name)
        {
            if (!File.Exists(name))
                return;

            try
            {
                Log.Verbose("rm " + name.Relative());
                File.Delete(name);
            }
            catch (Exception e)
            {
                Log.Warning("Failed to delete " + name.Relative() + ": " + e.Message);
            }
        }

        public static void DeleteDirectory(string name)
        {
            if (!Directory.Exists(name))
                return;

            try
            {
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