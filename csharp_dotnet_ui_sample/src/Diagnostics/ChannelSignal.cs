namespace csharp_dotnet_ui_sample.Diagnostics;

/// <summary>
/// The strength of the signals that other devices send on a channel of the region.
/// </summary>
/// <param name="FrequencyMhz">The frequency of the channel in MHz.</param>
/// <param name="Dbm">The strength in dBm.</param>
public sealed record ChannelSignal(double FrequencyMhz, int Dbm);
