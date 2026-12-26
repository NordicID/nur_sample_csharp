using NurApiDotNet;

namespace csharp_dotnet_ui_sample.Tags;

/// <summary>
/// A part of the tag memory that has its own lock.
/// </summary>
public enum LockArea
{
    UserMemory = NurApi.LOCK_USERMEM,
    Tid = NurApi.LOCK_TIDMEM,
    Epc = NurApi.LOCK_EPCMEM,
    AccessPassword = NurApi.LOCK_ACCESSPWD,
    KillPassword = NurApi.LOCK_KILLPWD
}
