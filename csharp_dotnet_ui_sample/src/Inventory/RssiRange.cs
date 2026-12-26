using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// The signal strengths in dBm that the reader accepts. It ignores tags outside them. 0 means no limit.
/// </summary>
public sealed class RssiRange
{
    public int Min { get; set; }
    public int Max { get; set; }

    public bool IsValid => Min <= Max || Min == 0;

    public static RssiRange From(NurApi.RssiFilter filter)
    {
        return new RssiRange { Min = filter.min, Max = filter.max };
    }

    public NurApi.RssiFilter ToFilter()
    {
        return new NurApi.RssiFilter { min = Min, max = Max };
    }
}
