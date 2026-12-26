using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// The radio settings of the reader. They last until it restarts, unless they are stored in it with
/// <see cref="NurApi.StoreCurrentSetup()"/>.
/// </summary>
public sealed class ReaderSettings
{
    /// <summary>
    /// How much less than full power the reader sends, in steps. 0 is full power.
    /// </summary>
    public int TxLevel { get; set; }

    /// <summary>
    /// One of the NurApi.RFPROFILE values.
    /// </summary>
    public int RfProfile { get; set; }

    /// <summary>
    /// A bit for each antenna that is in use.
    /// </summary>
    public uint AntennaMask { get; set; }

    /// <summary>
    /// The only antenna to use, or <see cref="NurApi.ANTENNAID_AUTOSELECT"/> for all in the mask.
    /// </summary>
    public int SelectedAntenna { get; set; }

    public RssiRange InventoryRssi { get; private init; } = new();
    public RssiRange ReadRssi { get; private init; } = new();
    public RssiRange WriteRssi { get; private init; } = new();

    public int ReadTimeoutMs { get; set; }
    public int WriteTimeoutMs { get; set; }

    /// <summary>
    /// One of the NurApi.NUR_AUTOPER values.
    /// </summary>
    public int PowerSave { get; set; }

    /// <summary>
    /// How long the reader waits before it sleeps, or 0 for never. The reader uses at least 500 ms.
    /// </summary>
    public int SleepAfterMs { get; set; }

    public static ReaderSettings Read(NurApi api)
    {
        NurApi.ModuleSetup setup = api.GetModuleSetup();
        return new ReaderSettings
        {
            TxLevel = setup.txLevel,
            RfProfile = setup.rfProfile,
            AntennaMask = setup.antennaMaskEx,
            SelectedAntenna = setup.selectedAntenna,
            InventoryRssi = RssiRange.From(setup.inventoryRssiFilter),
            ReadRssi = RssiRange.From(setup.readRssiFilter),
            WriteRssi = RssiRange.From(setup.writeRssiFilter),
            ReadTimeoutMs = setup.readTO,
            WriteTimeoutMs = setup.writeTO,
            PowerSave = setup.periodSetup,
            SleepAfterMs = setup.toSleepTime
        };
    }

    /// <exception cref="FormatException">The reader would not accept the settings. The message is for the user.
    /// </exception>
    public void Check()
    {
        if (AntennaMask == 0)
        {
            throw new FormatException("Select at least one antenna.");
        }
        if (!InventoryRssi.IsValid || !ReadRssi.IsValid || !WriteRssi.IsValid)
        {
            throw new FormatException("A minimum RSSI must not be higher than the maximum.");
        }
    }

    public void Write(NurApi api)
    {
        // This is a copy, but the RSSI filters in it are still those of NurApi. So they are replaced and not changed,
        // or NurApi would not see a difference and would not send them.
        NurApi.ModuleSetup setup = api.GetModuleSetup();
        setup.txLevel = TxLevel;
        setup.rfProfile = RfProfile;
        setup.antennaMaskEx = AntennaMask;
        setup.selectedAntenna = SelectedAntenna;
        setup.inventoryRssiFilter = InventoryRssi.ToFilter();
        setup.readRssiFilter = ReadRssi.ToFilter();
        setup.writeRssiFilter = WriteRssi.ToFilter();
        setup.readTO = ReadTimeoutMs;
        setup.writeTO = WriteTimeoutMs;
        setup.periodSetup = PowerSave;
        setup.toSleepTime = SleepAfterMs;
        // The flags tell which settings to use. NurApi sends only those that are different from the ones of the reader.
        api.SetModuleSetup(
            NurApi.SETUP_TXLEVEL | NurApi.SETUP_RFPROFILE | NurApi.SETUP_ANTMASKEX | NurApi.SETUP_SELECTEDANTENNA
            | NurApi.SETUP_INVRSSIFILTER | NurApi.SETUP_READRSSIFILTER | NurApi.SETUP_WRITERSSIFILTER
            | NurApi.SETUP_READTIMEOUT | NurApi.SETUP_WRITETIMEOUT | NurApi.SETUP_AUTOPERIOD
            | NurApi.SETUP_TO_SLEEP_TIME,
            ref setup);
    }
}
