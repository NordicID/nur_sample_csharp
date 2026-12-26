using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// Reads and writes the memory of one tag.
/// </summary>
/// <remarks>
/// <para>Many tags can be in range, and they can even have the same EPC. So the tag is identified once. Each later
/// command selects it as the <see cref="TagSelector"/> says, and checks that it is the identified tag before it reads or
/// writes. NurApi also has commands without a selection, such as ReadTag and WriteTag. They take any tag that answers,
/// so they are not used here.</para>
/// <para>All methods wait for the reader, so call them only with <see cref="Reader.ReaderSession"/>.</para>
/// </remarks>
public sealed class TagAccess
{
    /// <summary>
    /// The reader writes at most 244 bytes with one command.
    /// </summary>
    private const int MaxWriteWords = 122;

    private readonly TagId _tag;
    /// <summary>
    /// The tag, selected in the way that the user wants.
    /// </summary>
    private readonly SelectedTag _selected;
    /// <summary>
    /// The tag, selected in the safest way, to check what the commands have done.
    /// </summary>
    private readonly SelectedTag _safest;

    /// <param name="api">The connected reader.</param>
    /// <param name="tag">The identified tag.</param>
    /// <param name="selector">How the reader selects it.</param>
    /// <param name="password">The access password of the tag, or 0 if its memory is not locked.</param>
    /// <exception cref="FormatException">The tag cannot be selected like this. The message is for the user.</exception>
    public TagAccess(NurApi api, TagId tag, TagSelector selector, uint password)
    {
        _tag = tag;
        _selected = new SelectedTag(api, selector.SelectionFor(tag), password);
        _safest = new SelectedTag(api, TagSelector.SafestFor(tag).SelectionFor(tag), password);
    }

    /// <summary>
    /// Finds the tag with an EPC, and reads what later commands need to select it. If several tags have this EPC, it
    /// takes the one that answers first.
    /// </summary>
    /// <param name="api">The connected reader.</param>
    /// <param name="epc">The EPC of the tag.</param>
    /// <param name="tid">The TID of the tag, if the inventory got it with FastID, or empty.</param>
    public static TagId Identify(NurApi api, byte[] epc, byte[] tid)
    {
        if (epc.Length == 0)
        {
            throw new TagException("This tag has an empty EPC, so it cannot be told from other tags.");
        }
        // The EPC and the TID can always be read without a password.
        SelectedTag Select(TagSelection selection) => new(api, selection, 0);

        bool tidIsKnown = Tid.HasSerialNumber(tid);
        SelectedTag first = Select(tidIsKnown ? TagSelection.ByTid(tid) : TagSelection.ByEpc(epc));
        byte[] pcAndEpc = ReadPcAndEpc(first, epc);
        if (!tidIsKnown)
        {
            first = Select(TagSelection.ByPcAndEpc(pcAndEpc));
        }
        var found = new TagId(pcAndEpc[..EpcBank.PcBytes], epc, first.ReadAll(NurApi.BANK_TID));
        if (found.HasSerialNumber)
        {
            ReadPcAndEpc(Select(TagSelection.ByTid(found.Tid)), epc); // checks that both belong to the same tag
        }
        return found;
    }

    /// <summary>
    /// Checks that the selected tag is the identified one. This does not help if several tags match, because another
    /// one can answer the next time. The user must then keep the others away.
    /// </summary>
    public void CheckTag()
    {
        CheckTid(_selected);
        if (!_tag.HasSerialNumber)
        {
            ReadPcAndEpc(_selected, _tag.Epc); // other tags can have the same TID
        }
    }

    /// <inheritdoc cref="SelectedTag.ReadAll"/>
    public byte[] Read(int bank)
    {
        CheckTag();
        return _selected.ReadAll(bank);
    }

    /// <inheritdoc cref="SelectedTag.MeasureRssi"/>
    public int MeasureRssi()
    {
        return _selected.MeasureRssi();
    }

    /// <summary>
    /// Writes the words of a bank that are different, and checks that the tag has them.
    /// </summary>
    /// <param name="bank">One of the NurApi.BANK values.</param>
    /// <param name="before">The content of the bank that was read earlier.</param>
    /// <param name="after">The new content, with the same length.</param>
    /// <exception cref="TagException">Writing failed. The message tells what has been written.</exception>
    public void Write(int bank, byte[] before, byte[] after)
    {
        if (!Read(bank).SequenceEqual(before))
        {
            throw new TagException("The memory is not the same any more as when it was read, so nothing was written."
                + " Read it again.");
        }
        string written = "";
        foreach (WordRange range in WordRange.Changes(before, after, MaxWriteWords))
        {
            byte[] data = range.Of(after);
            Try($"{written}Writing {range} failed, and a part of it can be on the tag.",
                () => _selected.Write(bank, range.Address, data));
            byte[] content = Try($"{written}Checking {range} after writing failed.",
                () => _safest.Read(bank, range.Address, data.Length));
            if (!content.SequenceEqual(data))
            {
                throw new TagException($"{written}The tag has other data in {range} than was written.",
                    canHaveChangedTag: true);
            }
            written += $"Written: {range}. ";
        }
    }

    /// <summary>
    /// Writes a new EPC with any length, and checks that the tag has it.
    /// </summary>
    /// <remarks>
    /// The reader writes in several steps, and selects the tag again for each one. If it selected the tag by the EPC,
    /// it would lose it on the way. So a tag with a serial number is always selected by its TID here, and then this can
    /// also be called again after a failure. For other tags, the user should select a part that does not change.
    /// </remarks>
    /// <returns>The tag with its new EPC.</returns>
    public TagId WriteEpc(byte[] newEpc)
    {
        SelectedTag target = _tag.HasSerialNumber ? _safest : _selected;
        CheckTid(target); // not the EPC, because after a failure it can be a mixture of the old and the new one
        byte[] oldPc = target.Read(NurApi.BANK_EPC, EpcBank.PcWord, EpcBank.PcBytes);
        byte[] pcAndEpc = EpcBank.WithPc(oldPc, newEpc);
        var changed = new TagId(pcAndEpc[..EpcBank.PcBytes], newEpc, _tag.Tid);
        Exception? failure = null;
        try
        {
            target.Write(NurApi.BANK_EPC, EpcBank.PcWord, pcAndEpc);
        }
        catch (Exception e) // the tag can have the whole EPC although an answer was lost, so look before giving up
        {
            failure = e;
        }
        if ((failure == null || !TagError.IsReaderGone(failure)) && HasEpc(changed))
        {
            return changed;
        }
        string reason = failure == null ? "The new EPC was not found on the tag." : TagError.Explain(failure);
        throw new TagException($"Writing the EPC failed, and the tag can have a part of it. {reason}"
            + " Then write the EPC again. If the tag is not found any more, close this window and run the inventory"
            + " again.", canHaveChangedTag: true, failure);
    }

    private void CheckTid(SelectedTag tag)
    {
        byte[] tid = tag.ReadAll(NurApi.BANK_TID);
        if (!Tid.UniquePart(tid).SequenceEqual(Tid.UniquePart(_tag.Tid)))
        {
            throw new TagException("Another tag answered, so nothing was done. Keep other tags away, or select the tag"
                + " in another way.");
        }
    }

    private bool HasEpc(TagId changed)
    {
        SelectedTag tag = _tag.HasSerialNumber
            ? _safest
            : _selected.With(TagSelection.ByPcAndEpc([.. changed.Pc, .. changed.Epc]));
        try
        {
            ReadPcAndEpc(tag, changed.Epc);
            return true;
        }
        catch (Exception) // the caller tells the user that the EPC was not found
        {
            return false;
        }
    }

    /// <summary>
    /// Reads the PC and the EPC, and checks that the tag has this EPC.
    /// </summary>
    private static byte[] ReadPcAndEpc(SelectedTag tag, byte[] epc)
    {
        byte[] pcAndEpc = tag.Read(NurApi.BANK_EPC, EpcBank.PcWord, EpcBank.PcBytes + epc.Length);
        return EpcBank.HasEpc(pcAndEpc, epc)
            ? pcAndEpc
            : throw new TagException("Another tag answered. Keep other tags away and try again.");
    }

    private static void Try(string failure, Action command)
    {
        Try(failure, () =>
        {
            command();
            return true;
        });
    }

    private static T Try<T>(string failure, Func<T> command)
    {
        try
        {
            return command();
        }
        catch (Exception e)
        {
            throw new TagException($"{failure} {TagError.Explain(e)}", canHaveChangedTag: true, e);
        }
    }
}
