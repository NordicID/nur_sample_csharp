using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Diagnostics;

/// <summary>
/// An input or output line of the reader.
/// </summary>
/// <param name="Index">The number of the pin in NurApi, where 0 is GPIO 1.</param>
/// <param name="Type">One of the NurApi.GPIO_TYPE values.</param>
/// <param name="IsOn">The level of the pin.</param>
public sealed record GpioPin(int Index, int Type, bool IsOn)
{
    public string Name => NameOf(Index);

    public string TypeName => Type switch
    {
        NurApi.GPIO_TYPE_INPUT => "Input",
        NurApi.GPIO_TYPE_OUTPUT => "Output",
        NurApi.GPIO_TYPE_RFIDON or NurApi.GPIO_TYPE_RFIDREAD => "RFID light",
        NurApi.GPIO_TYPE_BEEPER => "Beeper",
        NurApi.GPIO_TYPE_ANTCTL1 or NurApi.GPIO_TYPE_ANTCTL2 => "Antenna control",
        _ => "Special"
    };

    public bool IsOutput => Type == NurApi.GPIO_TYPE_OUTPUT;

    /// <summary>
    /// The name of a pin on the reader, where the numbers start from 1.
    /// </summary>
    public static string NameOf(int index)
    {
        return $"GPIO {index + 1}";
    }

    public static IReadOnlyList<GpioPin> ReadAll(NurApi api)
    {
        List<GpioPin> pins = [];
        foreach ((int index, NurApi.GpioEntry entry) in api.GetGPIOConfig().Index())
        {
            if (entry.available)
            {
                pins.Add(new GpioPin(index, entry.type, api.GetGPIOStatus(index).state));
            }
        }
        return pins;
    }

    /// <summary>
    /// Switches an output. The new level lasts until the reader restarts.
    /// </summary>
    public void SwitchTo(NurApi api, bool on)
    {
        NurApi.GpioEntry[] config = api.GetGPIOConfig();
        // The reader refuses to switch an output that is not enabled. An output gets a level as soon as it is enabled,
        // and the edge tells which one.
        config[Index].enabled = true;
        config[Index].edge = on ? NurApi.GPIO_EDGE_RISING : NurApi.GPIO_EDGE_FALLING;
        api.SetGPIOConfig(config);
        api.SetGPIOStatus(Index, on);
    }
}
