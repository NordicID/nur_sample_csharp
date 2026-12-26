using csharp_dotnet_ui_sample.Inventory;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.ViewModels;

/// <summary>
/// What the pages of the settings show for one reader. The controls change the values in it, and nothing is sent to the
/// reader before <see cref="Write"/>. After that, a new form is read.
/// </summary>
/// <remarks>
/// This and the settings in it are classes and not records. Records with the same values are equal, and then a control
/// would not notice the new form and would go on changing the old one.
/// </remarks>
public sealed class SettingsForm
{
    public static IReadOnlyList<Choice> ProfileChoices { get; } =
    [
        new(NurApi.RFPROFILE_ROBUST, "Robust"),
        new(NurApi.RFPROFILE_NOMINAL, "Nominal"),
        new(NurApi.RFPROFILE_HIGHSPEED, "High speed"),
        new(NurApi.RFPROFILE_HIGHSPEED_2, "High speed 2"),
        new(NurApi.RFPROFILE_FAST, "Fast"),
        new(NurApi.RFPROFILE_AUTOSET, "Auto")
    ];

    // The names of these in NurApi are of the time when the reader sends, for example 25 percent.
    public static IReadOnlyList<Choice> PowerSaveChoices { get; } =
    [
        new(NurApi.NUR_AUTOPER_OFF, "None"),
        new(NurApi.NUR_AUTOPER_50, "Up to 100 ms without tags"),
        new(NurApi.NUR_AUTOPER_33, "Up to 500 ms without tags"),
        new(NurApi.NUR_AUTOPER_25, "Up to 1000 ms without tags"),
        new(NurApi.NUR_AUTOPER_FORCE_100MS, "Always 100 ms"),
        new(NurApi.NUR_AUTOPER_FORCE_500MS, "Always 500 ms"),
        new(NurApi.NUR_AUTOPER_FORCE_1000MS, "Always 1000 ms")
    ];

    private SettingsForm(NurApi api)
    {
        Capabilities = api.GetDeviceCaps();
        Settings = ReaderSettings.Read(api);
        InventoryRead = Capabilities.invRead ? InventoryRead.Read(api) : null;
        Gen2X = Capabilities.gen2x ? Gen2XSettings.Read(api) : null;

        // The level is not the power but how much less than full power it is.
        PowerChoices = Enumerable.Range(0, Capabilities.txSteps)
            .Select(level => new Choice(level, $"{Capabilities.maxTxdBm - level * Capabilities.txAttnStep} dBm"))
            .ToList();
        List<AntennaMapping> antennas = api.GetAntennaList();
        Antennas = antennas.Select(antenna => new AntennaChoice(Settings, antenna.AntennaId, antenna.Name)).ToList();
        SelectedAntennaChoices =
        [
            new(NurApi.ANTENNAID_AUTOSELECT, "All in use"),
            .. antennas.Select(antenna => new Choice(antenna.AntennaId, antenna.Name))
        ];

        Summary = $"{LabelOf(PowerChoices, Settings.TxLevel)}  ·  {api.GetRegionInfo().name}"
            + (HasRfProfile ? $"  ·  {LabelOf(ProfileChoices, Settings.RfProfile)}" : "");
    }

    public ReaderSettings Settings { get; }

    /// <summary>
    /// Null if the reader does not have this.
    /// </summary>
    public InventoryRead? InventoryRead { get; }

    /// <summary>
    /// Null if the reader does not have this.
    /// </summary>
    public Gen2XSettings? Gen2X { get; }

    public bool HasRfProfile => Capabilities.rfProfile;
    public bool HasSleep => Capabilities.sleep;

    public IReadOnlyList<Choice> PowerChoices { get; }
    public IReadOnlyList<AntennaChoice> Antennas { get; }
    public IReadOnlyList<Choice> SelectedAntennaChoices { get; }

    /// <summary>
    /// The most important settings that the reader uses.
    /// </summary>
    public string Summary { get; }

    private NurApi.DeviceCapabilites Capabilities { get; }

    public static SettingsForm Read(NurApi api)
    {
        return new SettingsForm(api);
    }

    /// <exception cref="FormatException">A value is not valid. The message is for the user.</exception>
    public void Check()
    {
        Settings.Check();
        Gen2X?.ToConfig(); // only for its exception
    }

    public void Write(NurApi api)
    {
        Settings.Write(api);
        InventoryRead?.Write(api);
        Gen2X?.Write(api);
    }

    private static string LabelOf(IReadOnlyList<Choice> choices, int value)
    {
        return choices.FirstOrDefault(choice => choice.Value == value)?.Label ?? value.ToString();
    }
}
