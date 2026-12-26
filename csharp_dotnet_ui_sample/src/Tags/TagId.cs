namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// What is known of one tag, to find the same one again. <see cref="TagAccess.Identify"/> creates it.
/// </summary>
/// <param name="Pc">The protocol control word, which is before the EPC in the memory.</param>
/// <param name="Epc">The EPC, which is never empty.</param>
/// <param name="Tid">The whole TID bank. Few tags have none, and then it is empty.</param>
public sealed record TagId(byte[] Pc, byte[] Epc, byte[] Tid)
{
    /// <summary>
    /// If not, another tag can have the same EPC and TID.
    /// </summary>
    public bool HasSerialNumber => Tags.Tid.HasSerialNumber(Tid);
}
