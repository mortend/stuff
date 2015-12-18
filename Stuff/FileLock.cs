using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Stuff
{
    public struct FileLock : IDisposable
    {
        readonly LockFile[] _locks;

        public FileLock(params string[] filenames)
        {
            _locks = new LockFile[filenames.Length];

            for (int i = 0; i < _locks.Length; i++)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filenames[i]));
                _locks[i].Filename = filenames[i] + ".lock";
            }

            var rand = new Random();
            for (int tries = 0; !TryAquireAll(); )
            {
                tries++;
                if (tries == 3000)
                    throw new TimeoutException("Failed to lock " + this + ", aborting after " + tries + " tries");
                if (tries % 50 == 0)
                    Log.Warning("Failed to lock " + this + ", retrying...");

                // Spin wait while another process owns the file,
                // Some randomness helps with race conditions
                Thread.Sleep(rand.Next(200, 500));
            }
        }

        public void Dispose()
        {
            foreach (var e in _locks)
                e.Release();
        }

        public override string ToString()
        {
            return _locks.Length == 0
                ? "(empty)"
                : _locks[0].Filename.Relative().Quote() + (
                        _locks.Length > 1
                            ? " (+" + (_locks.Length - 1) + ")"
                            : null
                    );
        }

        bool TryAquireAll()
        {
            int aquired = 0;
            for (int i = 0; i < _locks.Length; i++)
                if (_locks[i].Stream != null || _locks[i].TryAquire())
                    aquired++;

            if (aquired == _locks.Length)
                return true;

            foreach (var e in _locks)
                e.Release();

            return false;
        }

        struct LockFile
        {
            internal string Filename;
            internal FileStream Stream;

            internal bool TryAquire()
            {
                try
                {
                    Stream = File.Open(Filename, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                    return true;
                }
                catch (IOException)
                {
                    Stream = null;
                    return false;
                }
            }

            internal void Release()
            {
                if (Stream == null)
                    return;

                Stream.Dispose();

                try
                {
                    File.Delete(Filename);
                }
                catch
                {
                    // ignore 
                }
            }
        }
    }
}
