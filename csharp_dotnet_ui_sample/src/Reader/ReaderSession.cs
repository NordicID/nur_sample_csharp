using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Reader;

/// <summary>
/// Owns the connection to the reader. All commands to the reader go through this class.
/// </summary>
/// <remarks>
/// A NurApi command blocks until the reader answers, so it must not run on the thread of the user interface.
/// This class runs the commands on background threads, one at a time and in the order in which they were given.
/// Its methods can be called from any thread. All except <see cref="Dispose"/> return at once.
/// </remarks>
public sealed class ReaderSession : IDisposable
{
    private const string ConnectionLost = "The connection to the reader was lost.";
    private const string ConnectingFailed = "Connecting failed. Check that the reader is on, that the address is"
        + " correct and that no other program uses the reader.";
    private static readonly TimeSpan PingInterval = TimeSpan.FromSeconds(10);

    private readonly NurApi _api = new();
    /// <summary>
    /// Runs one task at a time. Only its tasks use NurApi and change the status.
    /// </summary>
    private readonly TaskFactory _worker = new(new ConcurrentExclusiveSchedulerPair().ExclusiveScheduler);
    private readonly Timer _pingTimer;
    /// <summary>
    /// Ends the latest attempt to connect, for which the worker could wait for 10 seconds. It belongs to the callers
    /// and not to the worker, because the worker is busy then.
    /// </summary>
    private volatile CancellationTokenSource _attempt = new();
    private volatile ReaderStatus _status = new(ReaderState.Disconnected);
    private bool _reconnectAutomatically = true;

    public ReaderSession()
    {
        // NurApi calls this on a thread of its own, which must not send commands or wait. The event can also be late,
        // so it only starts a check of how things are now.
        _api.ConnectionStatusEvent += (_, _) => _worker.StartNew(CheckConnection);
        _api.IOChangeEvent += (_, e) => HandleIoChange(e.data);
        _pingTimer = new Timer(_ => _worker.StartNew(Ping), null, PingInterval, PingInterval);
    }

    /// <summary>
    /// Tells that <see cref="Status"/> has changed. It is raised on a background thread.
    /// </summary>
    public event Action<ReaderStatus>? StatusChanged;

    /// <summary>
    /// A result of a continuous inventory, with or without filters. It is raised on a thread of NurApi, which must not
    /// send commands. The sender is the <see cref="NurApi"/> with the tags.
    /// </summary>
    public event EventHandler<NurApi.InventoryStreamEventArgs> InventoryResult
    {
        add
        {
            _api.InventoryStreamEvent += value;
            _api.InventoryExEvent += value;
        }
        remove
        {
            _api.InventoryStreamEvent -= value;
            _api.InventoryExEvent -= value;
        }
    }

    /// <summary>
    /// A GPIO input has changed. It gives the number of the pin, where 0 is GPIO 1, and whether the pin is on now. It is
    /// raised on a thread of NurApi, which must not send commands.
    /// </summary>
    public event Action<int, bool>? GpioChanged;

    /// <summary>
    /// NurApi has logged a message. It can be raised on any thread, and a handler must not send commands.
    /// </summary>
    public event EventHandler<NurApi.LogEventArgs> NurApiLogged
    {
        add => _api.LogEvent += value;
        remove => _api.LogEvent -= value;
    }

    public ReaderStatus Status => _status;

    /// <summary>
    /// Is cancelled when the connection must close. A long command has to watch it, because closing waits for the
    /// command. Take it before giving the command to <see cref="RunAsync{T}"/>.
    /// </summary>
    public CancellationToken Closing => _attempt.Token;

    /// <summary>
    /// Connects to a reader. If another one is connected, that connection is closed first. The result comes with
    /// <see cref="StatusChanged"/>.
    /// </summary>
    public void Connect(ReaderAddress address)
    {
        var attempt = new CancellationTokenSource();
        _ = Interlocked.Exchange(ref _attempt, attempt).CancelAsync();
        _worker.StartNew(() =>
        {
            if (attempt.IsCancellationRequested)
            {
                return;
            }
            Publish(new ReaderStatus(ReaderState.Connecting, address));
            // Without AutoReconnect, NurApi waits here for the connection and gives up after about 10 seconds.
            // With it, NurApi would return at once and try for ever, also if the address is wrong.
            _api.AutoReconnect = false;
            // Disconnect() is the only method of NurApi that is called while another one is running. It ends the wait.
            using CancellationTokenRegistration cancel = attempt.Token.Register(_api.Disconnect);
            try
            {
                _api.Connect(address.Uri);
                Publish(new ReaderStatus(ReaderState.Connected, address, ReaderDetails.Read(_api)));
            }
            catch (Exception) // NurApi passes on the exceptions of a port or a socket as they are
            {
                _api.Disconnect(); // the connection can be open, if only reading the details failed
                // Whoever cancelled the attempt has already given the worker the next task, which tells the new state.
                if (!attempt.IsCancellationRequested)
                {
                    Publish(new ReaderStatus(ReaderState.Disconnected, address, Problem: ConnectingFailed));
                }
            }
        });
    }

    public void Disconnect()
    {
        _ = _attempt.CancelAsync();
        _worker.StartNew(() =>
        {
            _api.Disconnect(); // also stops the streams of the reader
            Publish(new ReaderStatus(ReaderState.Disconnected, _status.Address));
        });
    }

    /// <summary>
    /// Selects if a lost connection is opened again. Switching it off also ends the attempts that are going on.
    /// </summary>
    public void SetReconnectAutomatically(bool enabled)
    {
        _worker.StartNew(() =>
        {
            _reconnectAutomatically = enabled;
            if (!enabled && _status.State == ReaderState.Reconnecting)
            {
                HandleLostConnection();
            }
        });
    }

    /// <summary>
    /// Runs a command for the connected reader and returns its result.
    /// </summary>
    /// <exception cref="InvalidOperationException">No reader is connected.</exception>
    /// <exception cref="NurApiException">The reader did not accept the command or did not answer. If the connection
    /// breaks, the exception can also be one of the port or the socket.</exception>
    public Task<T> RunAsync<T>(Func<NurApi, T> command)
    {
        return _worker.StartNew(() => _status.State == ReaderState.Connected
            ? command(_api)
            : throw new InvalidOperationException("No reader is connected."));
    }

    /// <summary>
    /// Runs a command without a result, in the same way as <see cref="RunAsync{T}"/>.
    /// </summary>
    public Task RunAsync(Action<NurApi> command)
    {
        return RunAsync(api =>
        {
            command(api);
            return true;
        });
    }

    /// <summary>
    /// Disconnects and ends the threads of NurApi. Waits until that is done.
    /// </summary>
    public void Dispose()
    {
        _pingTimer.Dispose();
        _ = _attempt.CancelAsync();
        _worker.StartNew(() =>
        {
            _status = new ReaderStatus(ReaderState.Disconnected);
            _api.Dispose();
        }).Wait();
    }

    private void HandleIoChange(IOChangeData data)
    {
        // The others are sensors and triggers, which this application does not support.
        if (!data.sensor && data.source < NurApi.MAX_GPIO)
        {
            GpioChanged?.Invoke(data.source, data.dir == 1);
        }
    }

    private void CheckConnection()
    {
        if (_status.State == ReaderState.Connected && !_api.IsConnected())
        {
            HandleLostConnection();
        }
        else if (_status.State == ReaderState.Reconnecting && _api.IsConnected())
        {
            _api.AutoReconnect = false;
            try
            {
                Publish(new ReaderStatus(ReaderState.Connected, _status.Address, ReaderDetails.Read(_api)));
            }
            catch (Exception) // the connection was lost again
            {
                HandleLostConnection();
            }
        }
    }

    /// <summary>
    /// NurApi does not notice a network that has stopped working, for example when a cable is pulled out. Only a
    /// command does.
    /// </summary>
    private void Ping()
    {
        if (_status.State != ReaderState.Connected)
        {
            return;
        }
        try
        {
            _api.Ping();
        }
        catch (Exception) // a timeout, or an exception of the port or the socket
        {
            HandleLostConnection();
        }
    }

    private void HandleLostConnection()
    {
        _api.Disconnect(); // NurApi can still think that it is connected
        if (_reconnectAutomatically)
        {
            Publish(new ReaderStatus(ReaderState.Reconnecting, _status.Address, Problem: ConnectionLost));
            // Now NurApi returns at once, and tries until it succeeds or Disconnect() is called.
            _api.AutoReconnect = true;
            _api.Connect();
        }
        else
        {
            Publish(new ReaderStatus(ReaderState.Disconnected, _status.Address, Problem: ConnectionLost));
        }
    }

    private void Publish(ReaderStatus status)
    {
        _status = status;
        StatusChanged?.Invoke(status);
    }
}
