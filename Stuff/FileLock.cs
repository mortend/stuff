using System;
using System.IO;
using System.Threading;

namespace Stuff
{
    public struct FileLock : IDisposable
    {
        readonly String _lockName;
        readonly FileStream _fileStream;

        public FileLock(string filename)
        {
            _lockName = filename + ".lock";
            _fileStream = null;
            while (_fileStream == null)
            {
                try
                {
                    _fileStream = File.Open(_lockName, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException e)
                {
                    Log.Warning("failed to lock, spinning: " + e);
                    Thread.Sleep(100);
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
