using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Inventory;

/// <summary>
/// The setting to read some memory of each tag during the inventory. The reader does not store it, so it is off after a
/// restart.
/// </summary>
public sealed class InventoryRead
{
    public bool Active { get; set; }

    /// <summary>
    /// One of the NurApi.NUR_IR values. It tells if the data comes with the EPC or instead of it.
    /// </summary>
    public uint Type { get; private init; } = NurApi.NUR_IR_EPCDATA;

    /// <summary>
    /// One of the NurApi.BANK values.
    /// </summary>
    public int Bank { get; set; } = NurApi.BANK_TID;

    /// <summary>
    /// The first word to read. A word has 16 bits.
    /// </summary>
    public int Address { get; set; }

    /// <summary>
    /// How many words to read, from 1 to 32. 6 words of the TID bank usually include the serial number of the tag.
    /// </summary>
    public int Words { get; set; } = 6;

    public static InventoryRead Read(NurApi api)
    {
        NurApi.IrInformation config = api.GetInventoryRead();
        if (config.wLength == 0)
        {
            return new InventoryRead(); // the reader has not used this yet, so suggest something useful
        }
        return new InventoryRead
        {
            Active = config.active,
            Type = config.type,
            Bank = (int)config.bank,
            Address = (int)config.wAddress,
            Words = (int)config.wLength
        };
    }

    public void Write(NurApi api)
    {
        if (!Active)
        {
            api.InventoryReadCtl = false; // the reader keeps its other values
            return;
        }
        api.SetInventoryRead(new NurApi.IrInformation
        {
            active = true,
            type = Type,
            bank = (uint)Bank,
            wAddress = (uint)Address,
            wLength = (uint)Words
        });
    }
}
