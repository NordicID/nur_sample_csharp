namespace csharp_dotnet_ui_sample.Diagnostics;

/// <summary>
/// The power that came back from an antenna on one frequency.
/// </summary>
/// <param name="Antenna">The name of the antenna.</param>
/// <param name="FrequencyMhz">The frequency in MHz.</param>
/// <param name="Dbm">The power in dBm. It is -100 if the reader noticed none, which can mean a bad antenna connection.</param>
public sealed record ReflectedPower(string Antenna, double FrequencyMhz, double Dbm);
