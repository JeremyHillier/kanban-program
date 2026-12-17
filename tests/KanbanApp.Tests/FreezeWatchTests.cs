using System.Text;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using KanbanApp.Services;

namespace KanbanApp.Tests;

// A freeze raises no error, so the app writes one to crash.log itself: when it starts, what it was doing, and when it ends.
[Collection(WpfCollection.Name)]
public sealed class FreezeWatchTests(WpfDispatcherFixture wpf)
{
    private static List<FreezeStep> Missed(FreezeTracker tracker, int seconds) =>
        [.. Enumerable.Range(0, seconds).Select(_ => tracker.Check(answered: false))];

    [Fact]
    public void AShortPause_IsNotAFreeze()
    {
        var tracker = new FreezeTracker();
        Assert.DoesNotContain(FreezeStep.Frozen, Missed(tracker, FreezeTracker.FrozenAfter - 1));
        Assert.Equal(FreezeStep.None, tracker.Check(answered: true));
        Assert.DoesNotContain(FreezeStep.Frozen, Missed(tracker, FreezeTracker.FrozenAfter - 1)); // counted from the start again
    }

    [Fact]
    public void AFreeze_IsReportedOnce_AgainAtThirtySeconds_AndWhenItEnds()
    {
        var tracker = new FreezeTracker();
        var steps = Missed(tracker, 100);

        Assert.Equal(FreezeTracker.FrozenAfter - 1, steps.IndexOf(FreezeStep.Frozen));
        Assert.Equal(FreezeTracker.StillFrozenAfter - 1, steps.IndexOf(FreezeStep.StillFrozen));
        Assert.Equal(2, steps.Count(s => s is FreezeStep.Frozen or FreezeStep.StillFrozen));
        Assert.Equal(FreezeStep.Recovered, tracker.Check(answered: true));
        Assert.Equal(100, tracker.SecondsMissed);
        tracker.Reset();
        Assert.Equal(FreezeStep.None, tracker.Check(answered: true));
    }

    [Fact]
    public void ASlowPc_DoesNotFillTheLog()
    {
        var tracker = new FreezeTracker();
        var reports = 0;
        for (var i = 0; i < 200; i++)
        {
            reports += Missed(tracker, 10).Count(s => s == FreezeStep.Frozen);
            if (tracker.Check(answered: true) == FreezeStep.Recovered) tracker.Reset();
        }
        Assert.Equal(FreezeTracker.MostPerSession, reports);
    }

    [Theory]
    [InlineData(3.9, "busy")]
    [InlineData(0.0, "waiting")]
    [InlineData(1.5, "partly busy")]
    public void TheEntrySaysWhetherItWasBusyOrWaiting(double processorSeconds, string expected) =>
        Assert.StartsWith(expected + ":", FreezeTracker.Describe(processorSeconds, 4));

    // A window thread of its own, really blocked.
    [Fact]
    public void ABlockedWindowThread_IsWrittenWhileItIsStillStuck_AndAgainWhenItComesBack()
    {
        var log = new StringBuilder();
        string Read() { lock (log) return log.ToString(); }
        using var release = new ManualResetEventSlim();
        using var blocked = new ManualResetEventSlim();
        FreezeWatch? watch = null;
        Dispatcher? dispatcher = null;

        var thread = new Thread(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            watch = new FreezeWatch(dispatcher, () => "9.9.9 (Test)", text => { lock (log) log.Append(text); }, checkEveryMs: 50);
            watch.Start();
            dispatcher.BeginInvoke(() => { blocked.Set(); release.Wait(TimeSpan.FromSeconds(30)); });
            Dispatcher.Run();
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        try
        {
            Assert.True(blocked.Wait(TimeSpan.FromSeconds(10)));
            Assert.True(SpinWait.SpinUntil(() => Read().Contains("Not responding"), TimeSpan.FromSeconds(15)));
            Assert.Contains("version 9.9.9 (Test)", Read());
            Assert.Contains("waiting:", Read());
            Assert.DoesNotContain("responding again", Read());

            release.Set();
            Assert.True(SpinWait.SpinUntil(() => Read().Contains("responding again"), TimeSpan.FromSeconds(15)));
        }
        finally
        {
            release.Set();
            watch?.Stop();
            dispatcher?.InvokeShutdown();
        }
    }

    // The log may be emailed to support: what a control shows can be a task's or a person's name, so only its own name is used.
    [Fact]
    public void AClick_IsDescribedByTheControlsName_NeverByWhatItShows() => wpf.Run(() =>
    {
        var text = new TextBlock { Text = "Secret merger" };
        var row = new StackPanel { Children = { text } };
        Assert.Equal("TextBlock", RecentActions.Describe(text));

        var button = new Button { Name = "DoneButton", Content = "Secret merger" };
        Assert.Equal("DoneButton", RecentActions.Describe(button));
        Assert.Equal("Button", RecentActions.Describe(new Button { Content = "Secret merger" }));

        _ = new Border { Name = "CardBorder", Child = row };
        Assert.Equal("CardBorder", RecentActions.Describe(text));
        Assert.Equal("nothing", RecentActions.Describe(null));
    });

    [Fact]
    public void Typing_IsNeverRecorded_OnlyShortcuts()
    {
        Assert.Null(RecentActions.ShortcutName(Key.A, ModifierKeys.None));
        Assert.Null(RecentActions.ShortcutName(Key.A, ModifierKeys.Shift));
        Assert.Null(RecentActions.ShortcutName(Key.E, ModifierKeys.Control | ModifierKeys.Alt)); // AltGr+E is a letter
        Assert.Equal("Ctrl+S", RecentActions.ShortcutName(Key.S, ModifierKeys.Control));
        Assert.Equal("F1", RecentActions.ShortcutName(Key.F1, ModifierKeys.None));
    }
}
