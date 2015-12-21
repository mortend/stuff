using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace Stuff
{
    public struct FileLock : IDisposable
    {
        static readonly Random _rand = new Random();
        readonly LockFile[] _locks;

        public FileLock(params string[] filenames)
        {
            _locks = new LockFile[filenames.Length];

            for (int i = 0; i < _locks.Length; i++)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filenames[i]));
                _locks[i] = new LockFile(filenames[i] + ".lock");
            }

            for (int tries = 0; !TryAcquireAll(); )
            {
                tries++;
                if (tries == 2000)
                    throw new TimeoutException("Failed to lock " + this + ", aborting after " + tries + " tries");
                if (tries % 50 == 0)
                    Log.Warning("Failed to lock " + this + ", retrying...");

                // Spin wait while another process owns the file(s),
                // Some randomness helps with race conditions
                Thread.Sleep(_rand.Next(200, 500));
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
                            ? " (+ " + (_locks.Length - 1) + ")"
                            : null
                    );
        }

        bool TryAcquireAll()
        {
            int acquired = 0;
            foreach (var e in _locks)
                if (e.TryAcquire())
                    acquired++;

            if (acquired == _locks.Length)
                return true;

            foreach (var e in _locks)
                e.Release();

            return false;
        }

        class LockFile
        {
            internal readonly string Filename;
            FileStream _stream;

            internal LockFile(string filename)
            {
                Filename = filename;
            }

            internal bool TryAcquire()
            {
                if (_stream != null)
                    return true;

                try
                {
                    _stream = File.Open(Filename, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
                    return true;
                }
                catch (IOException)
                {
                    _stream = null;
                    return false;
                }
            }

            internal void Release()
            {
                if (_stream == null)
                    return;

                _stream.Dispose();
                _stream = null;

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
