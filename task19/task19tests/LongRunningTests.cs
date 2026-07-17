using System;
using System.Collections.Generic;
using System.Threading;
using Xunit;
using task19;

namespace task19tests;

public class LongRunningTests
{
    [Fact]
    public void Server_ShouldExecuteFiveCommandsThreeTimes_ThenHardStop()
    {
        var scheduler = new RoundRobinScheduler();
        var server = new ServerThread(scheduler);

        var outputLines = new List<string>();
        var testCommands = new List<TestCommand>();

        for (int i = 1; i <= 5; i++)
        {
            var cmd = new TestCommand(i, scheduler, server, msg => {
                lock (outputLines) outputLines.Add(msg);
            });
            testCommands.Add(cmd);
            scheduler.Add(cmd);
        }

        var controller = new HardStopControllerCommand(scheduler, server);
        scheduler.Add(controller);

        server.Start();

        bool finishedCleanly = server.InternalThread.Join(3000);

        Assert.True(finishedCleanly);

        foreach (var cmd in testCommands)
        {
            Assert.Equal(3, cmd.ExecutionCount);
        }

        Assert.Equal(15, outputLines.Count);
    }

    [Fact]
    public void HardStop_CalledFromExternalThread_ShouldThrowException()
    {
        var scheduler = new RoundRobinScheduler();
        var server = new ServerThread(scheduler);

        server.Start();

        Assert.Throws<InvalidOperationException>(() => server.HardStop());

        server.InternalThread.Interrupt();
    }
}
