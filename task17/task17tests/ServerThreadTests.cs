using System;
using System.Threading;
using Xunit;
using task17;

namespace task17tests;

public class ServerThreadTests
{
    private class CounterCommand : ICommand
    {
        public int ExecutionCount { get; private set; }
        public void Execute() => ExecutionCount++;
    }

    [Fact]
    public void HardStopCommand_ShouldStopImmediately_IgnoringRemainingCommands()
    {
        var server = new ServerThread();
        var cmd1 = new CounterCommand();
        var cmd2 = new CounterCommand();

        server.AddCommand(cmd1);
        server.AddCommand(new HardStopCommand(server)); 
        server.AddCommand(cmd2); 

        server.Start();
        server.InternalThread.Join(2000); 

        Assert.Equal(1, cmd1.ExecutionCount);
        Assert.Equal(0, cmd2.ExecutionCount); 
    }

    [Fact]
    public void SoftStopCommand_ShouldStop_OnlyAfterAllCommandsAreExecuted()
    {
        var server = new ServerThread();
        var cmd1 = new CounterCommand();
        var cmd2 = new CounterCommand();

        server.AddCommand(cmd1);
        server.AddCommand(new SoftStopCommand(server)); 
        server.AddCommand(cmd2);

        server.Start();
        server.InternalThread.Join(2000);

        Assert.Equal(1, cmd1.ExecutionCount);
        Assert.Equal(1, cmd2.ExecutionCount); 
    }

    [Fact]
    public void StopCommands_CalledFromExternalThread_ShouldThrowException()
    {
        var server = new ServerThread();
        server.Start();

        Assert.Throws<InvalidOperationException>(() => server.HardStop());
        Assert.Throws<InvalidOperationException>(() => server.SoftStop());

        server.InternalThread.Interrupt();
    }
}

