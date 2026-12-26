using System.Globalization;
using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// The settings of Gen2X, the Impinj extensions to the Gen2 protocol.
/// </summary>
public sealed class Gen2XSettings
{
    /// <summary>
    /// The kinds of tags that answer: 0 for all Gen2 tags, 1 for only Gen2X tags, 2 for both.
    /// </summary>
    public int InventoryMode { get; set; }

    /// <summary>
    /// A tag that has been read stays quiet, so that the others are found faster.
    /// </summary>
    public bool TagFocus { get; set; }

    /// <summary>
    /// Tags send their TID after the EPC, see <see cref="TagIdentity"/>.
    /// </summary>
    public bool FastId { get; set; }
    public bool PowerBoost { get; set; }
    public bool AcceptCrc5 { get; set; }

    /// <summary>
    /// Finds protected tags, which answer only to a reader that knows their PIN.
    /// </summary>
    public bool ProtectedMode { get; set; }

    /// <summary>
    /// The PIN as hexadecimal. It is a secret, so it must not be written to a log.
    /// </summary>
    public string Pin { get; set; } = "";

    /// <summary>
    /// Uses the ScanID command with the settings below to start the inventory.
    /// </summary>
    public bool ScanId { get; set; }
    public int ScanCode { get; set; }
    public int ScanCollisionResolution { get; set; }
    public int ScanProtection { get; set; }
    public int ScanIdType { get; set; }
    public int ScanCrypto { get; set; }
    public int ScanAppIdSize { get; set; }

    /// <summary>
    /// The application ID as hexadecimal. Only tags with this ID answer.
    /// </summary>
    public string ScanAppId { get; set; } = "";

    public static Gen2XSettings Read(NurApi api)
    {
        return From(api.GetGen2XConfig());
    }

    public void Write(NurApi api)
    {
        api.SetGen2XConfig(ToConfig());
    }

    public static Gen2XSettings From(NurApi.Gen2XConfig config)
    {
        var flags = (Gen2XFlags)config.flags;
        return new Gen2XSettings
        {
            InventoryMode = config.inventoryMode,
            TagFocus = flags.HasFlag(Gen2XFlags.EanbleTagFocus),
            FastId = flags.HasFlag(Gen2XFlags.EnableFastID),
            PowerBoost = flags.HasFlag(Gen2XFlags.EnablePowerBoost),
            AcceptCrc5 = flags.HasFlag(Gen2XFlags.AcceptCrc5AndCrc5Plus),
            ProtectedMode = flags.HasFlag(Gen2XFlags.EnableProtectedMode),
            Pin = config.protectedModePin.ToString("X8"),
            ScanId = flags.HasFlag(Gen2XFlags.EnableScanId),
            ScanCode = config.scanCodeType,
            ScanCollisionResolution = config.scanCRType,
            ScanProtection = config.scanProtectionType,
            ScanIdType = config.scanIdType,
            ScanCrypto = config.scanCrypto,
            ScanAppIdSize = config.scanIdAppSize,
            ScanAppId = config.scanIdAppId.ToString("X8")
        };
    }

    /// <exception cref="FormatException">The PIN or the application ID is not valid. The message is for the user.
    /// </exception>
    public NurApi.Gen2XConfig ToConfig()
    {
        // The reader takes only the whole configuration, so every field must have its value here.
        return new NurApi.Gen2XConfig
        {
            flags = (ushort)(Flag(TagFocus, Gen2XFlags.EanbleTagFocus)
                | Flag(FastId, Gen2XFlags.EnableFastID)
                | Flag(PowerBoost, Gen2XFlags.EnablePowerBoost)
                | Flag(AcceptCrc5, Gen2XFlags.AcceptCrc5AndCrc5Plus)
                | Flag(ProtectedMode, Gen2XFlags.EnableProtectedMode)
                | Flag(ScanId, Gen2XFlags.EnableScanId)),
            inventoryMode = (byte)InventoryMode,
            protectedModePin = ParseHex("PIN", Pin),
            scanCodeType = (byte)ScanCode,
            scanCRType = (byte)ScanCollisionResolution,
            scanProtectionType = (byte)ScanProtection,
            scanIdType = (byte)ScanIdType,
            scanCrypto = (byte)ScanCrypto,
            scanIdAppSize = (byte)ScanAppIdSize,
            scanIdAppId = ParseHex("app ID", ScanAppId)
        };
    }

    private static Gen2XFlags Flag(bool enabled, Gen2XFlags flag)
    {
        return enabled ? flag : 0;
    }

    private static uint ParseHex(string name, string text)
    {
        // The message does not repeat the text, because it can be a PIN.
        return uint.TryParse(text.Trim(), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out uint value)
            ? value
            : throw new FormatException($"The {name} must have 1 to 8 hexadecimal digits.");
    }
}
