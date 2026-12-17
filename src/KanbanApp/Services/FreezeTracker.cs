namespace KanbanApp.Services;

public enum FreezeStep { None, FirstMiss, Frozen, StillFrozen, Recovered }

// Decides when the app counts as frozen, from one question asked every second: has the window thread answered? Kept
// apart from the thread that asks (FreezeWatch) so it can be tested. It counts checks rather than reading a clock:
// while the PC sleeps no checks are made, so waking up is not taken for a freeze.
public sealed class FreezeTracker
{
    public const int FrozenAfter = 5;      // seconds without an answer
    public const int StillFrozenAfter = 30; // a second look, in case what it waits on has changed
    public const int MostPerSession = 20;  // a PC that is slow all day must not fill the log

    private int _missed;
    private int _logged;

    public int SecondsMissed => _missed;

    public FreezeStep Check(bool answered)
    {
        if (answered)
        {
            var wasFrozen = _missed >= FrozenAfter && _logged <= MostPerSession;
            if (!wasFrozen) _missed = 0; // kept on a recovery until Reset, for the line that says how long it was
            return wasFrozen ? FreezeStep.Recovered : FreezeStep.None;
        }

        _missed++;
        if (_missed == 1) return FreezeStep.FirstMiss;
        if (_missed == FrozenAfter) return ++_logged <= MostPerSession ? FreezeStep.Frozen : FreezeStep.None;
        return _missed == StillFrozenAfter && _logged <= MostPerSession ? FreezeStep.StillFrozen : FreezeStep.None;
    }

    public void Reset() => _missed = 0;

    // Most of a processor for the whole time: stuck in its own work. Next to nothing: waiting for something else.
    public static string Describe(double processorSeconds, double overSeconds)
    {
        var share = overSeconds <= 0 ? 0 : processorSeconds / overSeconds;
        var kind = share >= 0.6 ? "busy" : share <= 0.1 ? "waiting" : "partly busy";
        return FormattableString.Invariant($"{kind}: {processorSeconds:0.0} s of processor time in {overSeconds:0} s");
    }
}
