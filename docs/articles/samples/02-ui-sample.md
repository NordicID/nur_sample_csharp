# UI Sample

A desktop application, made with [Avalonia](https://avaloniaui.net/), that shows how to use NurApi in a real program:
finding and connecting to a reader, inventories, all the common settings including Gen2X, reading, writing, locking and
killing a tag, and diagnostics.

The code is in the folder
[csharp_dotnet_ui_sample](https://github.com/NordicID/nur_sample_csharp/tree/master/csharp_dotnet_ui_sample). Its
[README](https://github.com/NordicID/nur_sample_csharp/blob/master/csharp_dotnet_ui_sample/README.md) tells which file
has which subject.

This article explains the parts that are easy to get wrong in an application with a window. If you are new to NurApi,
read [Console Sample](01-console-sample.md) first.

> **Warning:** the sample can lock and kill tags, which can be impossible to undo. Use tags that can be thrown away.

## Running the UI sample

```sh
cd csharp_dotnet_ui_sample
dotnet run --project src
```

In Visual Studio, open `csharp_dotnet_ui_sample.slnx`. [Getting Started](../guide/02-getting-started.md) tells which
tools you need, and what to do if the reader is not found.

The application is made for Windows. The code does not depend on Windows, but it has not been tested on Linux.

## Commands in the background

A NurApi command waits until the reader answers. If it runs on the thread of the window, the window does not react
during that time. If commands run on several threads, they can come between each other.

So one class,
[ReaderSession](https://github.com/NordicID/nur_sample_csharp/blob/master/csharp_dotnet_ui_sample/src/Reader/ReaderSession.cs),
owns the `NurApi` object and runs all commands in the background, one at a time:

```csharp
private readonly TaskFactory _worker = new(new ConcurrentExclusiveSchedulerPair().ExclusiveScheduler);

public Task<T> RunAsync<T>(Func<NurApi, T> command)
{
    return _worker.StartNew(() => _status.State == ReaderState.Connected
        ? command(_api)
        : throw new InvalidOperationException("No reader is connected."));
}
```

The code of the window waits for the result with `await`, and the window keeps reacting:

```csharp
NurApi.ModuleSetup setup = await _session.RunAsync(api => api.GetModuleSetup());
```

A command that takes long, such as the antenna test, gets a `CancellationToken` and stops when the user disconnects.

## Events in the window

NurApi raises its events on threads of its own. A handler copies the data and returns. It must not send a command,
because that would wait for the thread that the handler is using.

Events that come seldom, such as a lost connection, are sent to the thread of the window:

```csharp
session.StatusChanged += status => Dispatcher.UIThread.Post(() => Show(status));
```

The object with this handler lives as long as the session. In a window that closes earlier, use a method as the handler
and remove it with `-=`, or the session keeps the closed window in memory.

The results of an inventory come many times a second, which is too often for this. The handler adds them to an
[InventoryModel](https://github.com/NordicID/nur_sample_csharp/blob/master/csharp_dotnet_ui_sample/src/Inventory/InventoryModel.cs),
and a timer of the window reads it five times a second.

The reader ends every inventory after about 20 seconds. The event then has `stopped` set, and the handler gives
`ReaderSession` a command that starts the inventory again.

## Lost connections

With `AutoReconnect`, NurApi opens a lost connection again. But it also tries for ever if the first address was wrong.
The sample therefore switches it off while it connects, and on when a connection is lost,
if the user wants that.

NurApi does not notice that a network cable was pulled out until a command fails. So the sample sends a `Ping()` every
10 seconds.

An inventory does not start again after a reconnection. The user can have left, and nobody would expect the radio to be
on.

## Changing settings

[ReaderSettings](https://github.com/NordicID/nur_sample_csharp/blob/master/csharp_dotnet_ui_sample/src/Inventory/ReaderSettings.cs)
writes the settings with `SetModuleSetup()`. Its flags tell which settings to use, and NurApi sends only those that
are different from the ones of the reader. After that the application reads the settings again, so the window shows what
the reader really uses.

Not all readers have all settings. `GetDeviceCaps()` tells what the reader has. Use it, and not the name of the model.

`SetGen2XConfig()` replaces the whole Gen2X configuration. To change one value, read the configuration, change it, and
write it back.

## Sending a command to the right tag

A command that takes any tag that answers can change the wrong one.
[TagAccess](https://github.com/NordicID/nur_sample_csharp/blob/master/csharp_dotnet_ui_sample/src/Tags/TagAccess.cs)
therefore does this:

- **Selects by the TID** if it has a serial number, unless the user chooses another way. It is unique, and it never
  changes. Two tags can have the same EPC.
- **Checks which tag answers** before it reads or writes.
- **Reads back** what it has written.
- **Does not select by the EPC while it writes the EPC.** The reader selects the tag again for each part of the write,
  and would lose it when the first part has changed. If the TID has no serial number, this cannot always be avoided, and
  the application warns before the write.

## Locking and killing

[TagSecurity](https://github.com/NordicID/nur_sample_csharp/blob/master/csharp_dotnet_ui_sample/src/Tags/TagSecurity.cs)
has more safeguards, because these commands can be impossible to undo:

- **A permanent lock and a kill are sent only once.** If the answer gets lost, the reader reports an error although the
  tag has done the command. The application then says that the result is not known, and lets the user check it.
- **A kill password of zero is refused**, because a tag with it cannot be killed.
- **A lock with a password needs one.** The tag accepts such a lock also without an access password, but then
  everybody can still use the memory.
- **A password is written one word at a time.** `SetAccessPassword()` writes both words with the old password. The tag
  takes them one by one, so after the first word the old password is not right any more.

## Scanning the channels

`ScanChannels()` measures the signals of other devices. In NurApi 6.0.6 only its first channel is correct, because it
reads the answer of the reader wrongly.
[ChannelScan](https://github.com/NordicID/nur_sample_csharp/blob/master/csharp_dotnet_ui_sample/src/Diagnostics/ChannelScan.cs)
sends the same command with `CustomCmd()` and reads the answer itself.
