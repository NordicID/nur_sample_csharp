using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tests;

/// <summary>
/// Makes tags as NurApi gives them.
/// </summary>
internal static class TestTags
{
    public const string EpcA = "112233445566778899AABBCC";
    public const string EpcB = "112233445566778899AABBDD";
    public const string TidA = "E28011B02000000000000001";

    public static NurApi.Tag Create(string epc, sbyte rssi = -50, ushort pc = 0x3000, int reads = 1)
    {
        return new NurApi.Tag
        {
            epc = Convert.FromHexString(epc), rssi = rssi, scaledRssi = 50, pc = pc, UpdateCount = reads
        };
    }
}
