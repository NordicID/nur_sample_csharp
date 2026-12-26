# Console Sample

A menu-driven console application that shows the basic NurApi operations: finding and connecting to a
reader, reading tags, and reading and writing tag memory. All the code is in one file,
[csharp_dotnet_console_sample.cs](https://github.com/NordicID/nur_sample_csharp/blob/master/csharp_dotnet_console_sample/csharp_dotnet_console_sample.cs).

To build and run it, see [Getting Started](../guide/02-getting-started.md).

## Menu

| Key | Operation | Method in the sample |
| --- | --- | --- |
| `1` | [Discover devices](#discovering-readers) and connect to one | `DiscoverDevices` |
| `2` | [Connect](#connecting) to an address you type | `ConnectToDevice` |
| `3` | Disconnect | `DisconnectDevice` |
| `4` | [Read tag memory during inventory](#reading-memory-during-inventory) | `InventoryRead` |
| `5` | [Inventory stream](#inventory-stream) | `InventoryStream` |
| `6` | [Single inventory](#single-inventory) | `SingleInventory` |
| `7` | [Read a tag's TID](#reading-and-writing-a-tag) | `ReadTIDMemory` |
| `8` | [Write a tag's EPC](#reading-and-writing-a-tag) | `WriteEPCMemory` |
| `9` | [Reader information](#reader-information-and-settings) | `ReaderInfo` |
| `0` | [Reader settings](#reader-information-and-settings) | `ReaderSettings` |
| `x` | Exit | |

Operations `3` to `0` are shown only when a reader is connected.

## Transports

`Main` registers the serial port and USB transports. Network connections need no registration.

```csharp
NurApiDotNet.SerialTransport.Support.Init();
NordicID.NurApi.USBTransport.Support.Init();
```

If you do not need one of them, remove its line. You can then also remove its NuGet package, but keep
the serial package if you use USB, because the USB package depends on it.

To find FR22 or other readers that use an FTDI USB chip, you may also need to set
`NordicID.NurApi.USBTransport.Support.EnableFTIDDeviceDiscovery = true` after `Init()`.

## Discovering readers

`NurDeviceDiscovery.Start()` reports readers on all registered transports until
`NurDeviceDiscovery.Stop()` is called with the same callback:

```text
Discovering devices.
Enter device number to connect or hit enter to continue without connecting
1) ser://com7
2) usb://com7
3) tcp://192.168.1.100
```

The same USB reader can be listed twice, as `usb://` and as `ser://`. Either one works.

The callback runs on background tasks, possibly several at a time, so the sample locks its device
list. It is also called when a reader disappears, with `args.Visible` set to `false`.

## Connecting

`Connect()` takes an address in one of these forms:

| Connection | Example |
| --- | --- |
| Network | `tcp://192.168.1.100` |
| USB | `usb://com7` (Windows), `usb:///dev/ttyACM0` (Linux) |
| First USB reader found | `usb://autoconnect` |
| Serial port | `ser://com4` (Windows), `ser:///dev/ttyS0` (Linux) |

`Connect()` returns before the connection is ready. `ConnectionStatusEvent` tells when it is, and the
sample waits for that for up to 10 seconds:

```csharp
// Clear possible leftover signal from earlier connection
mConnectedEvent.Reset();

connect();

if (!mConnectedEvent.WaitOne(mConnectTimeout))
{
    mNurApi.Disconnect();
    throw new Exception($"Could not connect to device in {mConnectTimeout} ms");
}
```

`Reset()` matters because NurApi reconnects automatically when a connection is lost. Each reconnection
sets the event too, and without the reset the next attempt would seem to succeed at once. To turn
automatic reconnection off, set `mNurApi.AutoReconnect = false`.

## Single inventory

An inventory finds the tags in the reader's range. `Inventory()` blocks until it is done, then
`FetchTags()` gets the tags from the reader:

```csharp
mNurApi.ClearTagsEx();
mNurApi.Inventory();
var tagStorage = mNurApi.FetchTags();
```

Use it when you need the tags in range right now, for example when the user presses a button.
Depending on the settings, antennas and region, it can take over 10 seconds.

## Inventory stream

In a stream the reader runs inventories continuously and reports tags through
`InventoryStreamEvent`. Use it to follow tags as they come and go, or to read large numbers of tags.
Do not read or write tags while a stream is running, or start another inventory: stop the stream first. Commands that
do not use the radio, such as `Ping()`, work during a stream, but many of them make the inventory slower.

The event handler shows three things to copy into your own application:

- **Lock the tag storage.** The event comes from a background thread.
- **Clear the added tags** after handling them, so that the next event has only new ones.
- **Restart the stream when it stops.** The reader stops by itself after about 20 seconds and sets
  `e.data.stopped`.

The restart must not happen if the user has just stopped the stream, or the reader would be left
running. The sample therefore keeps a flag, and uses the same lock for restarting and stopping:

```csharp
// In the event handler, when e.data.stopped is set
Task.Run(() => {
    lock (mStreamLock)
    {
        // Do not restart if user has stopped the stream
        if (!mStreamRunning)
            return;

        mNurApi.StartInventoryStream();   // error handling left out here
    }
});

// When the user stops the stream
lock (mStreamLock)
{
    mStreamRunning = false;
    mNurApi.StopInventoryStream();
}
```

## Reading memory during inventory

The reader can read a part of each tag's memory during the inventory and return it with the EPC. The
sample reads the first four words (8 bytes) of the TID bank:

```csharp
mNurApi.InventoryRead(true, NurApi.NUR_IR_EPCDATA, NurApi.BANK_TID, 0, 4);
```

When it is on, single inventory and inventory stream also print the data:

```text
#1 E28011B0A5050072E2DC36FC data[E28011B02000B6FC]; seen 1 times; ...
```

This makes inventories slower, so turn it off when you do not need it: select `4` again and answer
`n`.

## Reading and writing a tag

Both operations first run an inventory and pick the tag with the strongest signal (`FindNearestTag`).

**Reading the TID** reads 8 bytes from the start of the TID bank:

```csharp
var data = tag.ReadTag(0, false, NurApi.BANK_TID, 0, 8);
```

**Writing the EPC** asks for a new EPC as a hexadecimal string. Its length must be a multiple of four
characters, because tag memory is written in 16-bit words. `WriteEPC` also updates the EPC length
stored in the tag.

```csharp
tag.WriteEPC(0, false, newEpc);
```

> **Warning:** writing replaces the tag's EPC. The strongest signal is not always the tag you expect, so
> keep other tags out of range and check the EPC the sample shows before you enter a new one. Press
> Enter without typing anything to cancel.

The first two parameters are the access password and whether to use it. The sample works with tags that
are not protected by a password.

## Reader information and settings

`ReaderInfo` prints the name, serial numbers, firmware version, and GPIO and antenna counts from
`mNurApi.Info`.

`ReaderSettings` shows and changes two inventory settings:

| Setting | Range | Meaning |
| --- | --- | --- |
| `InventoryQ` | 0–15 | Sets the number of reply slots to 2^Q. It should be close to the number of tags in range. 0 lets the reader choose. |
| `InventorySession` | 0–3 | In session 0, tags answer again right away. In the others, a tag that has been read stays silent for a while, which helps with many tags. |

The sample does not store the settings in the reader's permanent memory. To do that in your own
application, call `StoreCurrentSetup()`.
