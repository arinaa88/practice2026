using System;
using System.Collections.Concurrent;
using System.Threading;

namespace task17;

public interface ICommand
{
    void Execute();
}

public class ServerThread
{
    private readonly BlockingCollection<ICommand> _queue = new();
    private readonly Thread _thread;
    private bool _running = true;
    private bool _softStopRequested = false;

    public Thread InternalThread => _thread;

    public ServerThread()
    {
        _thread = new Thread(ExecuteLoop);
    }

    public void Start() => _thread.Start();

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
            try
            {
                if (_softStopRequested && _queue.Count == 0)
                {
                    _running = false;
                    break;
                }

                if(_queue.TryTake(out var command, timeout: Timeout.InfiniteTimeSpan))
                {
                    command.Execute();
                }
            }
            catch (ThreadAbortException)
            {
                break;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при выполнении команды: {ex.Message}");
            }
        }
    }

    public void HardStop()
    {
        EnsureRunningInCurrentThread();
        _running = false;
        _queue.CompleteAdding();
    }

    public void SoftStop()
    {
        EnsureRunningInCurrentThread();
        _softStopRequested = true;
        _queue.CompleteAdding();
    }

    private void EnsureRunningInCurrentThread()
    {
        if (Thread.CurrentThread != _thread)
        {
            throw new InvalidOperationException("Данная команда остановки может быть вызвана только внутри целевого потока сервера.");
        }
    }
}


public class HardStopCommand : ICommand
{
    private readonly ServerThread _serverThread;

    public HardStopCommand(ServerThread serverThread) => _serverThread = serverThread;

    public void Execute() => _serverThread.HardStop();
}

public class SoftStopCommand : ICommand
{
    private readonly ServerThread _serverThread;

    public SoftStopCommand(ServerThread serverThread) => _serverThread = serverThread;

    public void Execute() => _serverThread.SoftStop();
}
