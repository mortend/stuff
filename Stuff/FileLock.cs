using System;
using System.IO;
using System.Threading;

namespace Stuff
{
    public struct FileLock : IDisposable
    {
        readonly string _lockName;
        readonly FileStream _fileStream;

        public FileLock(string filename)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(filename));

            _lockName = filename + ".lock";
            _fileStream = null;

            while (_fileStream == null)
            {
                try
                {
                    _fileStream = File.Open(_lockName, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException)
                {
                    // Spin wait while another process owns the file
                    Thread.Sleep(200);
                }
            }
        }

        public void Dispose()
        {
            _fileStream.Dispose();
            File.Delete(_lockName);
        }
    }
}
