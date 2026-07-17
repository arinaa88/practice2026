using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace task19;
public interface ICommand
{
    void Execute();
}

public interface IScheduler
{
    bool HasCommand();
    ICommand Select();
    void Add(ICommand cmd);
    void Remove(ICommand cmd);
}

public class RoundRobinScheduler : IScheduler
{
    private readonly List<ICommand> _tasks = new();
    private readonly object _lock = new();
    private int _currentIndex = 0;

    public bool HasCommand()
    {
        lock (_lock) return _tasks.Count > 0;
    }

    public ICommand Select()
    {
        lock (_lock)
        {
            if (_tasks.Count == 0) return null!;
            if (_currentIndex >= _tasks.Count) _currentIndex = 0;

            var cmd = _tasks[_currentIndex];
            _currentIndex++;
            return cmd;
        }
    }

    public void Add(ICommand cmd)
    {
        if (cmd == null) return;
        lock (_lock) _tasks.Add(cmd);
    }

    public void Remove(ICommand cmd)
    {
        lock (_lock)
        {
            int index = _tasks.IndexOf(cmd);
            if (index != -1)
            {
                _tasks.RemoveAt(index);
                if (_currentIndex > index) _currentIndex--;
            }
        }
    }
    public int GetTasksCount()
    {
        lock (_lock) return _tasks.Count;
    }
}

public class ServerThread
{
    private readonly BlockingCollection<ICommand> _queue = new();
    private readonly IScheduler _scheduler;
    private readonly Thread _thread;
    private bool _running = true;

    public Thread InternalThread => _thread;

    public ServerThread(IScheduler scheduler)
    {
        _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        _thread = new Thread(ExecuteLoop);
    }

    public void Start() => _thread.Start();

    public void AddCommand(ICommand command)
    {
        if (!_queue.IsAddingCompleted) _queue.Add(command);
    }

    private void ExecuteLoop()
    {
        while (_running)
        {
            if (_scheduler.HasCommand())
            {
                if (_queue.TryTake(out var newCommand))
                {
                    _scheduler.Add(newCommand);
                }

                var currentTask = _scheduler.Select();
                if (currentTask != null)
                {
                    ExecuteCommandSafely(currentTask);
                }
            }
            else
            {
                try
                {
                    if (_queue.TryTake(out var newCommand, timeout: Timeout.InfiniteTimeSpan))
                    {
                        _scheduler.Add(newCommand);
                    }
                }
                catch (Exception) { break; }
            }
        }
    }

    public void HardStop()
    {
        if (Thread.CurrentThread != _thread)
        {
            throw new InvalidOperationException("Команда HardStop должна выполняться только внутри самого потока сервера.");
        }
        _running = false;
        _queue.CompleteAdding();
    }

    private void ExecuteCommandSafely(ICommand command)
    {
        try
        {
            command.Execute();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Исключение перехвачено]: {ex.Message}");
        }
    }
}

public class HardStopCommand : ICommand
{
    private readonly ServerThread _serverThread;
    public HardStopCommand(ServerThread serverThread) => _serverThread = serverThread;
    public void Execute() => _serverThread.HardStop();
}

public class TestCommand : ICommand
{
    private readonly int _id;
    private readonly IScheduler _scheduler;
    private readonly ServerThread _server;
    private readonly Action<string> _logAction; 
    private int counter = 0;

    public int ExecutionCount => counter;

    public TestCommand(int id, IScheduler scheduler, ServerThread server, Action<string> logAction = null!)
    {
        _id = id;
        _scheduler = scheduler;
        _server = server;
        _logAction = logAction ?? (msg => Console.WriteLine(msg));
    }

    public void Execute()
    {
        _logAction($"Поток {_id} вызов {++counter}");

        if (counter >= 3)
        {
            _scheduler.Remove(this);
        }
    }
}

public class HardStopControllerCommand : ICommand
{
    private readonly RoundRobinScheduler _scheduler;
    private readonly ServerThread _server;

    public HardStopControllerCommand(RoundRobinScheduler scheduler, ServerThread server)
    {
        _scheduler = scheduler;
        _server = server;
    }

    public void Execute()
    {
        if (_scheduler.GetTasksCount() <= 1)
        {
            _scheduler.Remove(this);
            _server.HardStop();
        }
    }
}
