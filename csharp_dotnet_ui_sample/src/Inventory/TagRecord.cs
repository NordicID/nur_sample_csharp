using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// What the inventory has found out about one tag.
/// </summary>
public sealed record TagRecord
{
    public required TagIdentity Identity { get; init; }

    /// <summary>
    /// Tag memory as hexadecimal, if the reader is set to read it during the inventory, or empty.
    /// </summary>
    public required string Data { get; init; }

    /// <summary>
    /// What the tag has sent besides its EPC. Usually it is only the TID or only the data.
    /// </summary>
    public string TidAndData => $"{Identity.Tid} {Data}".Trim();

    /// <summary>
    /// The signal strength of the last read, in dBm.
    /// </summary>
    public required int Rssi { get; init; }
    public required double AverageRssi { get; init; }
    public required int MinRssi { get; init; }
    public required int MaxRssi { get; init; }

    /// <summary>
    /// The signal strength of the last read, from 0 to 100.
    /// </summary>
    public required int Signal { get; init; }
    public required int Reads { get; init; }
    public required string Antenna { get; init; }
    public required DateTime LastSeenUtc { get; init; }

    /// <summary>
    /// When the tag was read last, in the time zone of the user.
    /// </summary>
    public DateTime LastSeen => LastSeenUtc.ToLocalTime();

    public static TagRecord First(TagIdentity identity, NurApi.Tag tag, DateTime utcNow)
    {
        return new TagRecord
        {
            Identity = identity,
            Data = DataOf(tag),
            Rssi = tag.rssi,
            AverageRssi = tag.rssi,
            MinRssi = tag.rssi,
            MaxRssi = tag.rssi,
            Signal = tag.scaledRssi,
            Reads = tag.UpdateCount,
            Antenna = tag.PhysicalAntenna,
            LastSeenUtc = utcNow
        };
    }

    /// <summary>
    /// Adds what the tag has sent now. The TID and the data that are known already stay, if they did not come again.
    /// </summary>
    public TagRecord SeenAgain(TagIdentity identity, NurApi.Tag tag, DateTime utcNow)
    {
        // NurApi counts the reads since the last result, but keeps only the signal strength of the last one.
        int reads = Reads + tag.UpdateCount;
        string data = DataOf(tag);
        return this with
        {
            Identity = identity.Tid == "" ? identity with { Tid = Identity.Tid } : identity,
            Data = data == "" ? Data : data,
            Rssi = tag.rssi,
            AverageRssi = AverageRssi + (tag.rssi - AverageRssi) * tag.UpdateCount / reads,
            MinRssi = Math.Min(MinRssi, tag.rssi),
            MaxRssi = Math.Max(MaxRssi, tag.rssi),
            Signal = tag.scaledRssi,
            Reads = reads,
            Antenna = tag.PhysicalAntenna,
            LastSeenUtc = utcNow
        };
    }

    private static string DataOf(NurApi.Tag tag)
    {
        return tag.irData == null ? "" : Convert.ToHexString(tag.irData);
    }
}
