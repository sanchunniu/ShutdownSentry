using System;
using System.Threading;

namespace ShutdownSentry
{
    /// <summary>
    /// 每个程序使用独立的会话级命名互斥量：先启动的实例持有它，后启动的实例拿不到就直接退出。
    /// </summary>
    internal sealed class SingleInstanceGuard : IDisposable
    {
        private Mutex _mutex;

        private SingleInstanceGuard(Mutex mutex)
        {
            _mutex = mutex;
        }

        internal static SingleInstanceGuard TryAcquire(string name)
        {
            Mutex candidate = null;
            try
            {
                bool created;
                candidate = new Mutex(true, name, out created);
                if (!created)
                {
                    candidate.Dispose();
                    return null;
                }
                return new SingleInstanceGuard(candidate);
            }
            catch
            {
                // 极少数受限环境下若无法创建命名互斥量，不让程序因此无法使用。
                if (candidate != null)
                {
                    try { candidate.Dispose(); } catch { }
                }
                return new SingleInstanceGuard(null);
            }
        }

        public void Dispose()
        {
            if (_mutex == null) return;
            try { _mutex.ReleaseMutex(); } catch { }
            try { _mutex.Dispose(); } catch { }
            _mutex = null;
        }
    }
}
