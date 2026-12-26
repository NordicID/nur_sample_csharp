using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Diagnostics;

/// <summary>
/// Measures how much of the power comes back from each antenna that is in use, on each channel of the region.
/// </summary>
/// <remarks>
/// A part of the power always comes back, and how much depends on the antenna. If it is much more than before, the
/// antenna or its cable can be broken or loose.
/// </remarks>
public static class AntennaTest
{
    /// <summary>
    /// Runs the test, which takes 1 to 2 seconds for each antenna.
    /// </summary>
    /// <param name="api">The connected reader. It must not run an inventory.</param>
    /// <param name="measured">Gets each measurement at once, on the calling thread.</param>
    /// <param name="stop">Ends the test after the measurement that is going on.</param>
    public static void Run(NurApi api, Action<ReflectedPower> measured, CancellationToken stop)
    {
        int selectedAntenna = api.SelectedAntenna;
        try
        {
            foreach (AntennaMapping antenna in AntennasInUse(api))
            {
                if (stop.IsCancellationRequested)
                {
                    return;
                }
                api.SelectedAntenna = antenna.AntennaId; // the reader measures only this one
                Measure(api, antenna.Name, measured, stop);
            }
        }
        finally
        {
            api.SelectedAntenna = selectedAntenna;
        }
    }

    private static IEnumerable<AntennaMapping> AntennasInUse(NurApi api)
    {
        uint mask = api.AntennaMaskEx;
        return api.GetAntennaList().Where(antenna => (mask & 1u << antenna.AntennaId) != 0);
    }

    private static void Measure(NurApi api, string antenna, Action<ReflectedPower> measured, CancellationToken stop)
    {
        NurApi.RegionInfo region = api.GetRegionInfo();
        for (uint channel = 0; channel < region.channelCount && !stop.IsCancellationRequested; channel++)
        {
            uint khz = region.baseFrequency + channel * region.channelSpacing;
            measured(new ReflectedPower(antenna, khz / 1000.0, api.GetReflectedPowerValue(khz)));
        }
    }
}
