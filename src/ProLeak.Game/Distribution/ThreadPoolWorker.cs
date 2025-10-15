using System;
using System.Threading.Tasks;
using ProLeak.Core.Distribution;
using ProLeak.Core.Runtime;

namespace ProLeak.Game.Distribution;

/// <summary>Runs update work on the thread pool and hands each result to the main thread queue.</summary>
internal sealed class ThreadPoolWorker : IWorker
{
    private readonly MainThreadQueue _main;

    public ThreadPoolWorker(MainThreadQueue main) => _main = main;

    public void Run<T>(Func<T> work, Action<T> done) =>
        Task.Run(() =>
        {
            var result = work();
            _main.Enqueue(() => done(result));
        });
}
