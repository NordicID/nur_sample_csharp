using csharp_dotnet_ui_sample.Reader;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// Runs the inventory, once or without a break, and puts the results in an <see cref="InventoryModel"/>.
/// </summary>
/// <remarks>
/// The methods return at once and can be called from any thread. The commands run on the worker of the
/// <see cref="ReaderSession"/>, one at a time, and the private fields that change belong to it.
/// </remarks>
public sealed class InventoryService
{
    private readonly ReaderSession _session;
    private readonly InventoryModel _model;
    private volatile bool _running;
    /// <summary>
    /// The filters of the running inventory. With filters, it has other commands than without.
    /// </summary>
    private NurApi.InventoryExFilter[] _filtersInUse = [];

    public InventoryService(ReaderSession session, InventoryModel model)
    {
        _session = session;
        _model = model;
        session.StatusChanged += HandleReaderStatus;
        session.InventoryResult += HandleResult;
    }

    /// <summary>
    /// Tells that an inventory has started, ended or failed. It is raised on a background thread.
    /// </summary>
    public event Action<InventoryStatus>? StatusChanged;

    /// <summary>
    /// True while tags are read without a break. In a command of the <see cref="ReaderSession"/> it is exact, elsewhere
    /// it can be about to change.
    /// </summary>
    public bool IsRunning => _running;

    /// <summary>
    /// The filters for the next inventory. Without any, all tags are read.
    /// </summary>
    public IReadOnlyList<TagFilter> Filters { get; set; } = [];

    /// <summary>
    /// Forgets the earlier tags and reads tags until <see cref="Stop"/>. Does nothing if that is already going on.
    /// </summary>
    public void Start()
    {
        Execute("The inventory did not start", api =>
        {
            if (_running)
            {
                return;
            }
            api.ClearTagsEx(); // forget the tags of earlier inventories, here and in the reader
            bool fastId = UsesFastId(api);
            _model.Clear(DateTime.UtcNow);
            _model.Start(fastId, DateTime.UtcNow);
            _running = true;
            _filtersInUse = TagFilter.ToNurFilters(Filters);
            StartStream(api);
            StatusChanged?.Invoke(new InventoryStatus(true));
        });
    }

    /// <summary>
    /// Ends the inventory. Does nothing if none is running.
    /// </summary>
    public void Stop()
    {
        Execute("The inventory did not stop", api =>
        {
            if (!_running)
            {
                return;
            }
            EndRun(); // first, so that a late result does not start the inventory again
            if (_filtersInUse.Length > 0)
            {
                api.StopInventoryEx();
            }
            else
            {
                api.StopInventoryStream();
            }
        });
    }

    /// <summary>
    /// Runs one inventory and adds its tags to the earlier ones. Does nothing while another one is running.
    /// </summary>
    public void RunOnce()
    {
        Execute("The inventory failed", api =>
        {
            if (_running)
            {
                return;
            }
            api.ClearTagsEx();
            NurApi.InventoryExFilter[] filters = TagFilter.ToNurFilters(Filters);
            _model.Start(UsesFastId(api), DateTime.UtcNow);
            try
            {
                NurApi.InventoryResponse result = filters.Length > 0
                    ? api.InventoryEx(FilteredInventory(api), filters)
                    : api.Inventory();
                if (result.numTagsFound > 0)
                {
                    api.FetchTags(); // copies the tags from the reader to the storage of NurApi
                }
                _model.Add(TakeTags(api), result.roundsDone, result.collisions, result.Q, DateTime.UtcNow);
            }
            finally
            {
                _model.Stop(DateTime.UtcNow);
            }
            StatusChanged?.Invoke(new InventoryStatus(false));
        });
    }

    /// <summary>
    /// The reader ends the inventory when the connection ends. It does not start again after a reconnection, because
    /// the user could have left.
    /// </summary>
    private void HandleReaderStatus(ReaderStatus status)
    {
        if (status.State != ReaderState.Connected && _running)
        {
            EndRun(); // without a problem, because the session tells why the connection ended
        }
    }

    /// <summary>
    /// Runs on a thread of NurApi, which must not send commands.
    /// </summary>
    private void HandleResult(object? sender, NurApi.InventoryStreamEventArgs e)
    {
        _model.Add(TakeTags((NurApi)sender!), e.data.roundsDone, e.data.collisions, e.data.Q, DateTime.UtcNow);
        if (e.data.stopped)
        {
            Execute("The inventory stopped", StartAgain);
        }
    }

    /// <summary>
    /// The reader ends every inventory after about 20 seconds, so a longer one must be started again.
    /// </summary>
    private void StartAgain(NurApi api)
    {
        if (_running)
        {
            StartStream(api);
        }
    }

    private void StartStream(NurApi api)
    {
        try
        {
            if (_filtersInUse.Length > 0)
            {
                api.StartInventoryEx(FilteredInventory(api), _filtersInUse);
            }
            else
            {
                api.StartInventoryStream();
            }
        }
        catch
        {
            EndRun();
            throw;
        }
    }

    private void EndRun()
    {
        _running = false;
        _model.Stop(DateTime.UtcNow);
        StatusChanged?.Invoke(new InventoryStatus(false));
    }

    /// <summary>
    /// Runs a command and tells if it failed. Without a connection, the session does not run it. That is not told here,
    /// because the inventory has ended with the connection and the session tells why.
    /// </summary>
    private void Execute(string failure, Action<NurApi> command)
    {
        _session.RunAsync(api =>
        {
            try
            {
                command(api);
            }
            catch (Exception e) // caught on the worker, so that a later command cannot tell its status before this one
            {
                StatusChanged?.Invoke(new InventoryStatus(_running, $"{failure}. {ReaderError.Describe(e)}"));
            }
        });
    }

    private static bool UsesFastId(NurApi api)
    {
        return api.GetDeviceCaps().gen2x
            && ((Gen2XFlags)api.GetGen2XConfig().flags).HasFlag(Gen2XFlags.EnableFastID);
    }

    /// <summary>
    /// An inventory with filters does not use the settings of the reader, so this gives it the same ones.
    /// </summary>
    private static NurApi.InventoryExParams FilteredInventory(NurApi api)
    {
        return new NurApi.InventoryExParams
        {
            Q = api.InventoryQ,
            session = api.InventorySession,
            rounds = api.InventoryRounds,
            inventoryTarget = api.InventoryTarget,
            inventorySelState = NurApi.SELSTATE_SL // only the tags that the filters have selected
        };
    }

    /// <summary>
    /// Moves the tags out of the storage of NurApi, so that the next result has only the tags seen after this one.
    /// </summary>
    private static List<NurApi.Tag> TakeTags(NurApi api)
    {
        NurApi.TagStorage storage = api.GetTagStorage();
        lock (storage) // NurApi adds tags on another thread, and uses the same lock
        {
            List<NurApi.Tag> tags = [.. storage];
            storage.Clear();
            return tags;
        }
    }
}
