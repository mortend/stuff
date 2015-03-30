using System;
using System.IO;
using System.Threading;

namespace Stuff
{
    public struct FileLock : IDisposable
    {
        readonly Mutex _ipcMutex;

        public FileLock(string filename)
        {
            var lockName = Path.GetFullPath(filename).Replace(Path.DirectorySeparatorChar, '_');

            try
            {
                // Wait for anyone that might have locked this filename
                _ipcMutex = Mutex.OpenExisting(lockName);
                _ipcMutex.WaitOne();
            }
            catch
            {
                _ipcMutex = new Mutex(true, lockName);
            }
        }

        public void Dispose()
        {
            try
            {
                if (_ipcMutex != null)
                    _ipcMutex.ReleaseMutex();
            }
            catch
            {
                // Silent ignore for now, most likely current thread didn't own the Mutex
            }
        }
    }
}
