using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace task18;

public interface ICommand
{
    void Execute();
}

public interface IScheduler
{
    bool HasCommand();
    ICommand Select();
    void Add(ICommand cmd);
}

public class RoundRobinScheduler : IScheduler
{
    private readonly List<ICommand> _tasks = new();
    private readonly object _lock = new();
    private int _currentIndex = 0;

    public bool HasCommand()
    {
        lock (_lock)
        {
            return _tasks.Count > 0;
        }
    }

    public ICommand Select()
    {
        lock (_lock)
        {
            if (_tasks.Count == 0) return null!;

            if (_currentIndex >= _tasks.Count)
            {
                _currentIndex = 0;
            }

            var cmd = _tasks[_currentIndex];
            _currentIndex++;
            return cmd;
        }
    }

    public void Add(ICommand cmd)
    {
        if (cmd == null) return;
        lock (_lock)
        {
            _tasks.Add(cmd);
        }
    }

    public void Remove(ICommand cmd)
    {
        lock (_lock)
        {
            int index = _tasks.IndexOf(cmd);
            if (index != -1)
            {
                _tasks.RemoveAt(index);
                if (_currentIndex > index)
                {
                    _currentIndex--;
                }
            }
        }
    }
}

public class ServerThreadWithScheduler
{
    private readonly BlockingCollection<ICommand> _queue = new();
    private readonly IScheduler _scheduler;
    private readonly Thread _thread;
    private bool _running = true;

    public Thread InternalThread => _thread;

    public ServerThreadWithScheduler(IScheduler scheduler)
    {
        _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
        _thread = new Thread(ExecuteLoop);
    }

    public void Start() => _thread.Start();
    public void Stop() => _running = false;

    public void AddCommand(ICommand command)
    {
        if (!_queue.IsAddingCompleted)
        {
            _queue.Add(command);
        }
    }

    private void ExecuteLoop()
    {
        while (_running)
        {
            bool hasScheduledWork = _scheduler.HasCommand();

            if (hasScheduledWork)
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
                catch (ObjectDisposedException) { break; }
                catch (InvalidOperationException) { break; }
            }
        }
    }

    private void ExecuteCommandSafely(ICommand command)
    {
        try
        {
            command.Execute();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Ошибка при выполнении команды]: {ex.Message}");
        }
    }
}

