using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// Sends the commands for a tag that is selected in one way. It does not check which tag answers.
/// <see cref="TagAccess"/> does that.
/// </summary>
/// <param name="api">The connected reader.</param>
/// <param name="selection">What the memory of the tag must have.</param>
/// <param name="password">The access password of the tag, or 0 if its memory is not locked.</param>
/// <param name="attempts">How many times a command is sent at most, if it fails. Use 1 if repeating it can do harm.</param>
internal sealed class SelectedTag(NurApi api, TagSelection selection, uint password,
    int attempts = SelectedTag.ManyAttempts)
{
    /// <summary>
    /// A tag can move, or something can block the signal for a moment, so one failure means nothing. Writing needs more
    /// power than reading, so it can fail several times although reading works.
    /// </summary>
    public const int ManyAttempts = 5;

    /// <summary>
    /// With a password of 0 the reader would still send it to the tag, which can refuse that.
    /// </summary>
    private readonly bool _secured = password != 0;

    /// <summary>
    /// The same command settings with another selection.
    /// </summary>
    public SelectedTag With(TagSelection other)
    {
        return new SelectedTag(api, other, password, attempts);
    }

    /// <summary>
    /// Reads a whole memory bank. Of a very large one, the reader returns only the beginning.
    /// </summary>
    /// <returns>The content, which is empty if the tag does not have this bank.</returns>
    public byte[] ReadAll(int bank)
    {
        return ReadBytes(bank, 0, 0); // a length of 0 means all
    }

    /// <param name="bank">One of the NurApi.BANK values.</param>
    /// <param name="address">The first word.</param>
    /// <param name="bytes">The length, which must be whole words.</param>
    public byte[] Read(int bank, int address, int bytes)
    {
        byte[] content = ReadBytes(bank, address, bytes);
        return content.Length == bytes
            ? content
            : throw new TagException("The tag did not send all data. Try again.");
    }

    /// <summary>
    /// Writes whole words. One command can have at most 244 bytes.
    /// </summary>
    public void Write(int bank, int address, byte[] data)
    {
        Repeat(() =>
        {
            api.WriteSingulatedTag(password, _secured, (byte)selection.Bank, (uint)selection.StartBit,
                selection.Mask.Bits, selection.Mask.Data, (byte)bank, (uint)address, data);
            return true;
        });
    }

    /// <summary>
    /// Sets who can use a part of the memory.
    /// </summary>
    public void Lock(LockArea area, LockAction action)
    {
        Repeat(() =>
        {
            if (_secured)
            {
                api.SetLock(password, (byte)selection.Bank, (uint)selection.StartBit, selection.Mask.Bits,
                    selection.Mask.Data, (uint)area, (uint)action);
            }
            else
            {
                api.OpenStateLock((byte)selection.Bank, (uint)selection.StartBit, selection.Mask.Data,
                    selection.Mask.Bits, (uint)area, (uint)action);
            }
            return true;
        });
    }

    /// <summary>
    /// Kills the tag. This is sent only once, see <see cref="TagSecurity"/>.
    /// </summary>
    public void Kill(uint killPassword)
    {
        api.KillTag(killPassword, (byte)selection.Bank, (uint)selection.StartBit, selection.Mask.Bits,
            selection.Mask.Data);
    }

    /// <summary>
    /// Measures the signal strength of the tag once, in dBm.
    /// </summary>
    public int MeasureRssi()
    {
        // Without the flag to start continuous tracing, the reader measures only once.
        return api.TraceTag((byte)selection.Bank, (uint)selection.StartBit, selection.Mask.Bits, selection.Mask.Data,
            NurApi.TRACETAG_NO_EPC).rssi;
    }

    private byte[] ReadBytes(int bank, int address, int bytes)
    {
        return Repeat(() => api.ReadSingulatedTag(password, _secured, (byte)selection.Bank, (uint)selection.StartBit,
            selection.Mask.Bits, selection.Mask.Data, (byte)bank, (uint)address, bytes));
    }

    private T Repeat<T>(Func<T> command)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return command();
            }
            catch (NurApiException e) when (attempt < attempts && TagError.CanSucceedLater(e))
            {
                // the next attempt can succeed
            }
        }
    }
}
