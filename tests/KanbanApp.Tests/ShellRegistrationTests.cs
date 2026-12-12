using KanbanApp.Services;

namespace KanbanApp.Tests;

// The registration rule shared by task links and the emailed task file type.
public class ShellRegistrationTests
{
    [Fact]
    public void TheSameCommandInAnotherCase_IsNotWrittenAgain()
    {
        var command = ShellRegistration.CommandFor(Environment.ProcessPath!);
        var writes = 0;

        ShellRegistration.RegisterIfChanged(() => command.ToUpperInvariant(), (_, _) => writes++);
        ShellRegistration.RegisterIfChanged(() => command + " ", (_, _) => writes++); // not the same: written

        Assert.Equal(1, writes);
    }

    [Fact]
    public void AFailure_IsLeftToTheCaller()
    {
        Assert.Throws<UnauthorizedAccessException>(() =>
            ShellRegistration.RegisterIfChanged(() => throw new UnauthorizedAccessException(), (_, _) => { }));
    }

    [Fact]
    public void EachInMemoryRegistry_IsItsOwn()
    {
        ShellRegistration.InMemory(out var read1, out var write1, out var stored1);
        ShellRegistration.InMemory(out var read2, out _, out var stored2);

        write1("exe", "command");

        Assert.Equal("command", read1());
        Assert.Equal("command", stored1());
        Assert.Null(read2());
        Assert.Null(stored2());
    }
}
