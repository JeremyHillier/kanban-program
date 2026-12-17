using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Threading;

namespace KanbanApp.Services;

// Writes to crash.log when the app stops responding. A freeze raises no error, so without this the log (and so a problem
// report) says nothing about it. A background thread asks the window thread for an answer every second; after five
// without one (FreezeTracker) it writes an entry at once, because the next thing that happens may be the user ending the
// app: whether the window thread was busy or waiting, which program it was waiting on (WaitChain) and the last things
// that were done (RecentActions). If the app comes back, a second line says how long it was.
public sealed class FreezeWatch
{
    private readonly Dispatcher _dispatcher;
    private readonly Action<string> _write;
    private readonly Func<string> _version;
    private readonly int _checkEveryMs;
    private readonly FreezeTracker _tracker = new();
    private readonly uint _windowThreadId = GetCurrentThreadId();
    private volatile bool _answered = true;
    private volatile bool _stopped;

    // Made on the window thread, which is the one it watches.
    public FreezeWatch(Dispatcher dispatcher, Func<string> version, Action<string> write, int checkEveryMs = 1000)
    {
        _dispatcher = dispatcher;
        _version = version;
        _write = write;
        _checkEveryMs = checkEveryMs;
    }

    public void Start() => new Thread(Watch) { IsBackground = true, Name = "Freeze watch", Priority = ThreadPriority.AboveNormal }.Start();

    public void Stop() => _stopped = true;

    private void Watch()
    {
        var processorAtFirstMiss = 0.0;
        while (!_stopped && !_dispatcher.HasShutdownStarted)
        {
            try
            {
                if (_answered)
                {
                    _answered = false;
                    // At the priority of clicks and keys: an app that still redraws but takes no input is frozen too.
                    _dispatcher.BeginInvoke(DispatcherPriority.Input, () => _answered = true);
                }
                Thread.Sleep(_checkEveryMs);

                switch (_tracker.Check(_answered))
                {
                    case FreezeStep.FirstMiss:
                        processorAtFirstMiss = WindowThreadProcessorSeconds();
                        break;
                    case FreezeStep.Frozen:
                    case FreezeStep.StillFrozen:
                        Report(WindowThreadProcessorSeconds() - processorAtFirstMiss);
                        break;
                    case FreezeStep.Recovered:
                        _write($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  (responding again after about {_tracker.SecondsMissed * _checkEveryMs / 1000} seconds)\n\n");
                        _tracker.Reset();
                        break;
                }
            }
            catch (Exception)
            {
                // Watching must never be what harms the app; try again at the next check.
            }
        }
    }

    private void Report(double processorSeconds)
    {
        var entry = new StringBuilder();
        entry.Append($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  version {_version()}\n");
        entry.Append($"Not responding for {_tracker.SecondsMissed * _checkEveryMs / 1000} seconds\n");
        entry.Append($"   {FreezeTracker.Describe(processorSeconds, (_tracker.SecondsMissed - 1) * _checkEveryMs / 1000.0)}; memory {Environment.WorkingSet / (1024 * 1024)} MB\n");
        foreach (var action in RecentActions.Latest()) entry.Append($"   {action}\n");
        entry.Append('\n');
        _write(entry.ToString());

        // On its own, after the entry is safely written: this one asks Windows about other programs.
        if (WaitChain.Describe(_windowThreadId) is { } chain) _write($"   waiting on: {chain}\n\n");
    }

    private double WindowThreadProcessorSeconds()
    {
        var handle = OpenThread(ThreadQueryLimitedInformation, false, _windowThreadId);
        if (handle == IntPtr.Zero) return 0;
        try
        {
            return GetThreadTimes(handle, out _, out _, out var kernel, out var user) ? TimeSpan.FromTicks(kernel + user).TotalSeconds : 0;
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private const uint ThreadQueryLimitedInformation = 0x0800;

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("kernel32.dll")]
    private static extern IntPtr OpenThread(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, uint threadId);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetThreadTimes(IntPtr thread, out long created, out long ended, out long kernel, out long user);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
