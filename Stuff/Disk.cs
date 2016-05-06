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

        public static void TouchAllFiles(string dir)
        {
            foreach (var f in Directory.EnumerateDirectories(dir))
                TouchAllFiles(f);
            foreach (var f in Directory.EnumerateFiles(dir))
                TouchFile(f);
        }

        public static void TouchFile(string name)
        {
            try
            {
                File.SetLastWriteTimeUtc(name, DateTime.UtcNow);
            }
            catch (IOException)
            {
                // IOException usually means another process is also writing to the file,
                // which is what we want so we don't need to do anything here.
            }
            catch (Exception e)
            {
                Log.Warning("Failed to touch " + name.Relative() + ": " + e.Message);
            }
        }
    }
}