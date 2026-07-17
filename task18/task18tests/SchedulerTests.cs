using System;
using System.Threading;
using Xunit;
using task18;

namespace task18tests;

public class SchedulerTests
{
    private class MockQuantumCommand : ICommand
    {
        private readonly RoundRobinScheduler _scheduler;
        private readonly string _name;
        public int StepsExecuted { get; private set; } = 0;

        public MockQuantumCommand(string name, RoundRobinScheduler scheduler)
        {
            _name = name;
            _scheduler = scheduler;
        }

        public void Execute()
        {
            StepsExecuted++;
            if (StepsExecuted >= 2)
            {
                _scheduler.Remove(this);
            }
        }
    }

    [Fact]
    public void Scheduler_ShouldExecuteCommands_InRoundRobinOrder()
    {
        var scheduler = new RoundRobinScheduler();
        var server = new ServerThreadWithScheduler(scheduler);

        var cmdA = new MockQuantumCommand("A", scheduler);
        var cmdB = new MockQuantumCommand("B", scheduler);

        server.AddCommand(cmdA);
        server.AddCommand(cmdB);

        server.Start();

        Thread.Sleep(200);
        server.Stop();
        server.InternalThread.Join(1000);

        Assert.Equal(2, cmdA.StepsExecuted);
        Assert.Equal(2, cmdB.StepsExecuted);
        Assert.False(scheduler.HasCommand()); 
    }

    [Fact]
    public void Server_ShouldNotBlock_WhenSchedulerHasWork()
    {
        var scheduler = new RoundRobinScheduler();
        var server = new ServerThreadWithScheduler(scheduler);

        var cmdA = new MockQuantumCommand("A", scheduler);
        server.AddCommand(cmdA);

        server.Start();

        bool exitedCleanly = server.InternalThread.Join(500);
        server.Stop();

        Assert.False(exitedCleanly); 
        Assert.Equal(2, cmdA.StepsExecuted); 
    }
}

