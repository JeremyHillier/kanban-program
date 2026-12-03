using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Data.Sqlite;

namespace KanbanApp.Tests;

// A throwaway folder per test, so nothing ever touches the real task file, config, or backups.
internal sealed class TempFolder : IDisposable
{
    public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KanbanApp.Tests", Guid.NewGuid().ToString("N"));

    public TempFolder() => Directory.CreateDirectory(Path);

    public string File(string name) => System.IO.Path.Combine(Path, name);

    public void Dispose()
    {
        // Pooled SQLite connections keep the file open, which would block deleting the folder.
        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}

// MainViewModel applies its theme through Application.Current, and WPF objects belong to the thread
// that made them. So one WPF Application lives on a dedicated STA thread for the whole run, and each
// board test's body is marshalled onto that thread with Run.
public sealed class WpfDispatcherFixture : IDisposable
{
    private readonly Dispatcher _dispatcher;

    public WpfDispatcherFixture()
    {
        using var ready = new ManualResetEventSlim();
        Dispatcher? dispatcher = null;
        var thread = new Thread(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            KanbanApp.Services.WindowsStartup.UseInMemoryStore(); // never the real Run key
            KanbanApp.Services.TaskLinks.UseInMemoryRegistry(out _); // nor the real link registration
            KanbanApp.Services.TaskFileType.UseInMemoryRegistry(out _); // nor the real file-type registration
            KanbanApp.Services.UserDictionary.FolderOverride = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "KanbanTests-UserDictionary"); // nor the real dictionary file
            // pack://application:,,, addresses (the spelling variants, say) resolve against the application assembly: here, the app under test.
            typeof(Application).GetField("_resourceAssembly", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!.SetValue(null, typeof(KanbanApp.ViewModels.MainViewModel).Assembly);
            _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            ready.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();
        _dispatcher = dispatcher!;
    }

    // Each test starts with no words left on this PC by an earlier one (a board opens with its file's words plus the PC's).
    public void Run(Action action) => _dispatcher.Invoke(() =>
    {
        try { System.IO.File.Delete(new KanbanApp.Services.UserDictionary().PcWordsPath); } catch { }
        action();
    });

    public void Dispose() => _dispatcher.InvokeShutdown();
}

[CollectionDefinition(Name)]
public sealed class WpfCollection : ICollectionFixture<WpfDispatcherFixture>
{
    public const string Name = "WPF";
}
