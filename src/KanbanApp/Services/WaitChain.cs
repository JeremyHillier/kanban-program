using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KanbanApp.Services;

// What a thread is waiting for, from Windows' Wait Chain Traversal: what Task Manager's "Analyze wait chain" shows. It
// follows window messages, COM calls (Outlook) and locks into the program at the other end, and gives that program's name.
public static class WaitChain
{
    private const int MostNodes = 16;
    private const int NodeSize = 280; // WAITCHAIN_NODE_INFO: type, status, then a union whose largest part is a lock's name
    private const uint FollowOtherPrograms = 0x7; // out of process, including COM and critical sections

    private const int ThreadNode = 8;
    private const int StatusBlocked = 3;

    // "window message > OUTLOOK (blocked) > lock > ..."; null when the thread waits on nothing Windows can name.
    public static string? Describe(uint threadId)
    {
        RegisterComCallback();
        var session = OpenThreadWaitChainSession(0, IntPtr.Zero);
        if (session == IntPtr.Zero) return null;
        var nodes = Marshal.AllocHGlobal(NodeSize * MostNodes);
        try
        {
            var count = MostNodes;
            if (!GetThreadWaitChain(session, IntPtr.Zero, FollowOtherPrograms, threadId, ref count, nodes, out var isCycle)) return null;
            count = Math.Min(count, MostNodes);

            var parts = new List<string>();
            for (var i = 1; i < count; i++) // the first node is the thread itself
            {
                var node = nodes + i * NodeSize;
                var type = Marshal.ReadInt32(node);
                parts.Add(type == ThreadNode
                    ? ProgramName(Marshal.ReadInt32(node, 8)) + (Marshal.ReadInt32(node, 4) == StatusBlocked ? " (also waiting)" : "")
                    : KindOf(type));
            }
            if (parts.Count == 0) return null;
            return string.Join(" > ", parts) + (isCycle ? " (each waits on the other)" : "");
        }
        finally
        {
            Marshal.FreeHGlobal(nodes);
            CloseThreadWaitChainSession(session);
        }
    }

    private static string ProgramName(int processId)
    {
        if (processId == Environment.ProcessId) return "this app";
        try
        {
            using var process = Process.GetProcessById(processId);
            return process.ProcessName;
        }
        catch (Exception)
        {
            return $"program {processId}";
        }
    }

    private static string KindOf(int type) => type switch
    {
        1 => "lock", 2 => "window message", 3 => "mutex", 4 => "call to another program", 5 => "COM call",
        6 => "thread", 7 => "program ending", 9 => "COM start", 11 => "network", 12 => "shared folder", _ => "something unnamed",
    };

    private static bool _comRegistered;

    // Without this Windows can't see through a COM call to the program that is answering it.
    private static void RegisterComCallback()
    {
        if (_comRegistered) return;
        _comRegistered = true;
        if (NativeLibrary.TryLoad("ole32.dll", out var ole)
            && NativeLibrary.TryGetExport(ole, "CoGetCallState", out var callState)
            && NativeLibrary.TryGetExport(ole, "CoGetActivationState", out var activationState))
        {
            RegisterWaitChainCOMCallback(callState, activationState);
        }
    }

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern IntPtr OpenThreadWaitChainSession(uint flags, IntPtr callback);

    [DllImport("advapi32.dll")]
    private static extern void CloseThreadWaitChainSession(IntPtr session);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetThreadWaitChain(IntPtr session, IntPtr context, uint flags, uint threadId, ref int nodeCount, IntPtr nodes,
        [MarshalAs(UnmanagedType.Bool)] out bool isCycle);

    [DllImport("advapi32.dll")]
    private static extern void RegisterWaitChainCOMCallback(IntPtr callState, IntPtr activationState);
}
