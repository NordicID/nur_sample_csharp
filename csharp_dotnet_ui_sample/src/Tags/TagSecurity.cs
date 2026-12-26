using NurApiDotNet;
using NurApiDotNet.Exceptions;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// Sets the passwords of one tag, locks its memory, and kills it.
/// </summary>
/// <remarks>
/// <para>A wrong tag, or a wrong lock, can often not be corrected any more. So this never uses the selection of the user,
/// which can match other tags. It always takes the safest one, and checks that the identified tag answers before it
/// changes anything.</para>
/// <para>A permanent lock and a kill are sent only once. If the answer gets lost, the tag has done it although the
/// reader reports an error. A second command would then fail in another way, and hide what has really happened. So the
/// user gets to know that the result is not known, and can check it.</para>
/// <para>All methods wait for the reader, so call them only with <see cref="Reader.ReaderSession"/>.</para>
/// </remarks>
/// <param name="api">The connected reader.</param>
/// <param name="tag">The identified tag.</param>
/// <param name="password">The access password of the tag, or 0 if it does not have one.</param>
public sealed class TagSecurity(NurApi api, TagId tag, uint password)
{
    private readonly TagSelector _selector = TagSelector.SafestFor(tag);

    /// <summary>
    /// Whether the lock action can never be undone.
    /// </summary>
    public static bool IsPermanent(LockAction action)
    {
        return action is LockAction.PermanentlyWritable or LockAction.PermanentlyLocked;
    }

    /// <summary>
    /// Sets a password, and checks that the tag has it.
    /// </summary>
    /// <remarks>
    /// The methods of NurApi for this, such as SetAccessPassword, write both words with one command. The tag takes them
    /// one by one, and the first one already changes the password that the reader needs for the second one. The tag is
    /// then left with a mixture of both passwords. So this writes one word at a time, and looks after each one which
    /// access password the tag has. Some chips use the same memory for both passwords, so this is also done for the
    /// kill password.
    /// </remarks>
    /// <param name="which">The password to set.</param>
    /// <param name="value">The new password, or 0 for none.</param>
    /// <exception cref="TagException">It failed. The message is for the user.</exception>
    public PasswordChange SetPassword(TagPassword which, uint value)
    {
        CheckTag(password);
        ReservedBank before = new(Select(password).Read(ReservedBank.Bank, 0, ReservedBank.Bytes));
        ReservedBank now = before;
        try
        {
            for (int word = 0; word < ReservedBank.PasswordWords; word++)
            {
                now = WritePasswordWord(now, ReservedBank.AddressOf(which) + word, ReservedBank.WordOf(value, word));
            }
        }
        catch (Exception e) when (now != before || !TagError.IsRefusal(e))
        {
            throw new TagException("Setting the password failed, and the tag can have only the first half of the new one."
                + $" {TagError.Explain(e)} Then set it again. If the access password is not right any more, try the first"
                + " half of the new password together with the second half of the old one, as 0x and 8"
                + " hexadecimal digits.",
                canHaveChangedTag: true, e);
        }
        TagPassword other = which == TagPassword.Kill ? TagPassword.Access : TagPassword.Kill;
        return new PasswordChange(now[TagPassword.Access], now[other] != before[other]);
    }

    /// <summary>
    /// Sets who can use a part of the memory. Some chips then also lock another part, so look with
    /// <see cref="CheckLock"/> what the tag has done.
    /// </summary>
    /// <exception cref="TagException">It failed. The message is for the user.</exception>
    public void Lock(LockArea area, LockAction action)
    {
        if (action == LockAction.Secured && password == 0)
        {
            // The tag would accept this. But with an access password of zero, everybody can still use the memory.
            throw new TagException("This lock needs an access password. Set one first. If the tag has one already, enter"
                + " it at the top of this window.");
        }
        CheckTag(password);
        if (password == 0)
        {
            CheckHasNoPassword();
        }
        try
        {
            Select(password, IsPermanent(action) ? 1 : SelectedTag.ManyAttempts).Lock(area, action);
        }
        catch (Exception e) when (!TagError.IsRefusal(e))
        {
            string hint = password == 0 ? " If the tag has an access password, enter it at the top of this window." : "";
            throw new TagException($"It is not known whether the tag has the new lock. {TagError.Explain(e)}{hint} Check"
                + " the locks before you try again.", canHaveChangedTag: true, e);
        }
    }

    /// <summary>
    /// Finds out how a part of the memory is locked. A tag has no command to ask this, so this tries to use the memory.
    /// It does not change the content.
    /// </summary>
    public LockState CheckLock(LockArea area)
    {
        CheckTag(password);
        if (area == LockArea.UserMemory && Select(password).ReadAll(NurApi.BANK_USER).Length == 0)
        {
            return LockState.Missing;
        }
        try
        {
            if (CanUse(area, Select(0)))
            {
                return LockState.Open;
            }
            if (password == 0)
            {
                return LockState.Locked;
            }
            return CanUse(area, Select(password)) ? LockState.Secured : LockState.PermanentlyLocked;
        }
        catch (Exception e) when (!TagError.IsReaderGone(e))
        {
            return LockState.Unknown; // so that the user still gets to know the locks of the other areas
        }
    }

    /// <summary>
    /// Kills the tag, and checks that it does not answer any more.
    /// </summary>
    /// <param name="killPassword">The kill password of the tag, see <see cref="TagInput.ParseKillPassword"/>.</param>
    /// <exception cref="TagException">The tag was not killed, or the result is not known. The message is for the user.
    /// </exception>
    public void Kill(uint killPassword)
    {
        ArgumentOutOfRangeException.ThrowIfZero(killPassword); // the standard says that a tag must refuse this
        CheckTag(0); // killing does not need the access password
        Exception? failure = null;
        bool answers = false;
        try
        {
            try
            {
                Select(0).Kill(killPassword);
            }
            catch (NurApiException e) when (!TagError.IsReaderGone(e))
            {
                failure = e; // the tag can be killed in spite of this, so look
            }
            answers = Answers();
        }
        catch (Exception e)
        {
            failure = e;
        }
        if (answers)
        {
            throw new TagException("The tag still answers, so it was not killed. Check the kill password, and keep the"
                + " tag close to the antenna.", reason: failure);
        }
        if (failure != null)
        {
            throw new TagException("It is not known whether the tag was killed. The reader reported an error, and the tag"
                + " has not answered since then. Hold it close to the antenna and check it before you try again.",
                canHaveChangedTag: true, failure);
        }
    }

    /// <summary>
    /// Whether the tag answers. If not, it is killed or out of range.
    /// </summary>
    public bool Answers()
    {
        try
        {
            CheckTag(0);
            return true;
        }
        catch (NurApiException e) when (e.error is NurApiErrors.NUR_ERROR_NO_TAG or NurApiErrors.NUR_ERROR_G2_SELECT)
        {
            return false;
        }
    }

    private SelectedTag Select(uint accessPassword, int attempts = SelectedTag.ManyAttempts)
    {
        return new SelectedTag(api, _selector.SelectionFor(tag), accessPassword, attempts);
    }

    /// <summary>
    /// Checks that the identified tag answers, and that the access password is right.
    /// </summary>
    private void CheckTag(uint accessPassword)
    {
        new TagAccess(api, tag, _selector, accessPassword).CheckTag();
    }

    /// <summary>
    /// Tries to use a part of the memory. A lock of a password also stops reading it. The other memory can always be
    /// read, so this writes a word that is there already.
    /// </summary>
    private static bool CanUse(LockArea area, SelectedTag selected)
    {
        try
        {
            switch (area)
            {
                case LockArea.KillPassword:
                case LockArea.AccessPassword:
                    TagPassword which = area == LockArea.KillPassword ? TagPassword.Kill : TagPassword.Access;
                    selected.Read(ReservedBank.Bank, ReservedBank.AddressOf(which), ReservedBank.PasswordBytes);
                    break;
                case LockArea.Epc:
                    Rewrite(selected, NurApi.BANK_EPC, EpcBank.PcWord);
                    break;
                case LockArea.Tid:
                    Rewrite(selected, NurApi.BANK_TID, 0);
                    break;
                default:
                    Rewrite(selected, NurApi.BANK_USER, 0);
                    break;
            }
            return true;
        }
        catch (NurApiException e) when (TagError.IsLocked(e))
        {
            return false;
        }
    }

    private static void Rewrite(SelectedTag selected, int bank, int address)
    {
        selected.Write(bank, address, selected.Read(bank, address, WordRange.WordBytes));
    }

    /// <summary>
    /// Without this, a lock command without the password would fail in a way that looks like a bad signal.
    /// </summary>
    private void CheckHasNoPassword()
    {
        byte[] content;
        try
        {
            content = Select(0).Read(ReservedBank.Bank, ReservedBank.AddressOf(TagPassword.Access),
                ReservedBank.PasswordBytes);
        }
        catch (NurApiException e) when (TagError.IsLocked(e))
        {
            return; // it cannot be found out, because it can also be zero and locked permanently
        }
        if (content.Any(b => b != 0))
        {
            throw new TagException("The tag has an access password. Enter it at the top of this window.");
        }
    }

    /// <summary>
    /// Writes one word of a password.
    /// </summary>
    /// <returns>What the tag has after that.</returns>
    private ReservedBank WritePasswordWord(ReservedBank before, int address, byte[] word)
    {
        // The access password after this, if the word belongs to it, or if the chip has only one memory for both.
        int accessAddress = ReservedBank.AddressOf(TagPassword.Access) + address % ReservedBank.PasswordWords;
        uint changedAccess = before.With(accessAddress, word)[TagPassword.Access];

        // The more likely one first, because each wrong password costs a second.
        bool isAccess = address >= ReservedBank.AddressOf(TagPassword.Access);

        ReservedBank now = before;
        for (int attempt = 1; !now.Has(address, word); attempt++)
        {
            Exception? failure = null;
            try
            {
                Select(now[TagPassword.Access], attempts: 1).Write(ReservedBank.Bank, address, word);
            }
            catch (NurApiException e) when (TagError.CanSucceedLater(e))
            {
                failure = e; // often the tag has the word, but the reader could not use the old password any more
            }
            uint oldAccess = now[TagPassword.Access];
            now = isAccess ? ReadPasswords(changedAccess, oldAccess) : ReadPasswords(oldAccess, changedAccess);
            if (attempt == SelectedTag.ManyAttempts && !now.Has(address, word))
            {
                throw failure ?? new TagException("The tag did not keep the new password.");
            }
        }
        return now;
    }

    /// <summary>
    /// Reads the passwords when it is not sure which of these access passwords the tag has.
    /// </summary>
    private ReservedBank ReadPasswords(params uint[] accessPasswords)
    {
        Exception? failure = null;
        for (int attempt = 1; attempt <= SelectedTag.ManyAttempts; attempt++)
        {
            foreach (uint accessPassword in accessPasswords.Distinct())
            {
                try
                {
                    return new ReservedBank(
                        Select(accessPassword, attempts: 1).Read(ReservedBank.Bank, 0, ReservedBank.Bytes));
                }
                catch (NurApiException e) when (!TagError.IsReaderGone(e))
                {
                    failure = e; // another password can be the right one
                }
            }
        }
        throw new TagException("The new password could not be checked.", canHaveChangedTag: true, failure);
    }
}
