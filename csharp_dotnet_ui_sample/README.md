# Brady C# sample application

A desktop application that shows how to use [NurApi](https://nordicid.github.io/nurapi-md-docs/) in a real program. It
is written in C# with [Avalonia](https://avaloniaui.net/). You can use it to try your Brady or Nordic ID UHF RFID
reader, and copy its code to your own application.

If you are new to NurApi, start with the [console sample](../csharp_dotnet_console_sample). It has the basic commands
in one file.

![The window during an inventory, with example tags](docs/inventory.png)

## Run the application

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and a reader. Run this in the folder of
this file:

```sh
dotnet run --project src
```

The first start downloads the NuGet packages, which can take some minutes.

The application searches for readers when it starts. Select **Connect** beside your reader, or type its address:

| Reader | Address |
| --- | --- |
| Network | `tcp://192.168.1.110`, or `tcp://192.168.1.110:4333` with the port |
| USB or serial port | `COM7` on Windows, `/dev/ttyACM0` on Linux |

- The search finds only the network readers in the same part of the network as your computer. Type the address of
  others.
- Only one program can use a USB or serial port at a time. Close the others first.
- The application is made for Windows. Its code does not depend on Windows, but it has not been tested on Linux.

To work on the code, open `csharp_dotnet_ui_sample.slnx` in Visual Studio 2026, or this folder in Visual Studio Code
with the C# Dev Kit.

## What it does

| Place | Functions |
| --- | --- |
| Inventory | Reads tags once or without a break, with statistics, filters, and the settings of the reader, also those of Gen2X. Click a tag to open its window. |
| Window of a tag | Reads the memory, writes the user memory and the EPC, measures the signal, sets the passwords, locks and kills. |
| Diagnostics | Shows the condition of the reader, switches GPIO outputs, tests the antennas, scans the channels, and restarts the reader. |
| Event log | Lists what has happened. |

The application asks the reader what it has, and shows only that. It does not decide by the model.

## Take care with these functions

> **Warning:** use tags that can be thrown away, and not ones that are attached to goods. A permanent lock and a kill
> can never be undone.

- **Writing** replaces what is in the tag.
- **Passwords:** a tag whose access password is lost can no longer be changed where it is locked. Write the password
  down before you set it.
- **Locking** can be permanent. **Permanently writable** is also a permanent lock: that part of the tag can never be
  locked again.
- **Killing** makes a tag silent for ever.
- **Settings** last until the reader restarts. With **Store to flash** they stay also after that. **Factory reset**
  removes all settings that are stored in the reader.
- **GPIO outputs** can control machines. Check what is wired to them before you switch them.

The application asks before it writes an EPC or a password, and before it locks or kills a tag. It does not ask before it
writes the user memory. For the permanent actions you also have to type the end of the EPC.

## Find the code that you need

The code is in [src](src). Only `Views`, `ViewModels` and `App` use Avalonia. You can copy the other folders to a
program with another user interface, or to a service.

| Subject | File |
| --- | --- |
| Register USB and serial ports, and create the objects | [App.axaml.cs](src/App.axaml.cs) |
| Find readers | [ReaderDiscovery.cs](src/Reader/ReaderDiscovery.cs) |
| Connect, keep the connection open, and open it again when it is lost | [ReaderSession.cs](src/Reader/ReaderSession.cs) |
| Find out what the reader has | [ReaderDetails.cs](src/Reader/ReaderDetails.cs) |
| Read tags once or without a break, with or without filters | [InventoryService.cs](src/Inventory/InventoryService.cs) |
| Select the tags to read | [TagFilter.cs](src/Inventory/TagFilter.cs) |
| Collect the tags and count statistics | [InventoryModel.cs](src/Inventory/InventoryModel.cs) |
| Read the TID or other memory during an inventory | [InventoryRead.cs](src/Inventory/InventoryRead.cs), [TagIdentity.cs](src/Inventory/TagIdentity.cs) |
| Change the power, antennas and other settings | [ReaderSettings.cs](src/Inventory/ReaderSettings.cs) |
| Gen2X settings | [Gen2XSettings.cs](src/Inventory/Gen2XSettings.cs) |
| Send a command to one tag and to no other | [TagSelector.cs](src/Tags/TagSelector.cs), [SelectedTag.cs](src/Tags/SelectedTag.cs) |
| Read and write tag memory, change the EPC, measure the signal | [TagAccess.cs](src/Tags/TagAccess.cs) |
| Set passwords, lock and kill | [TagSecurity.cs](src/Tags/TagSecurity.cs) |
| Health report, device info and GPIO | [HealthReport.cs](src/Diagnostics/HealthReport.cs), [DeviceInfo.cs](src/Diagnostics/DeviceInfo.cs), [GpioPin.cs](src/Diagnostics/GpioPin.cs) |
| Test the antennas and scan the channels | [AntennaTest.cs](src/Diagnostics/AntennaTest.cs), [ChannelScan.cs](src/Diagnostics/ChannelScan.cs) |
| Explain an error to the user | [ReaderError.cs](src/Reader/ReaderError.cs), [TagError.cs](src/Tags/TagError.cs) |

The [guide](https://nordicid.github.io/nur_sample_csharp/) explains the most important parts.

### Threads

NurApi commands wait for the reader, so they must not run on the thread of the window. This is how the application
does it:

- [ReaderSession](src/Reader/ReaderSession.cs) runs all commands on background threads, one after the other. `RunAsync`
  returns a `Task` with the result.
- Events come on threads of NurApi. The handlers copy the data and return at once. They never send commands.
- The view models use `Dispatcher.UIThread.Post` to change the window.
- During an inventory, events come faster than the window needs them. The inventory tab therefore reads the
  `InventoryModel` five times a second.

## Tests

`dotnet test` in the folder of this file runs the unit tests. They need no reader.

## Licenses

The application uses these packages, which NuGet downloads:

| Package | License |
| --- | --- |
| `NordicID.NurApi.Net`, `NordicID.NurApi.SerialTransport`, `NordicID.NurApi.USBTransport` | [Nordic ID Limited Software License Agreement](https://www.nordicid.com/wp-content/uploads/Nordic-ID_Limited-Software-License-Agreement-v1.0.pdf) |
| [Avalonia](https://avaloniaui.net/) with its data grid | MIT |
| [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) | MIT |
| [ScottPlot](https://scottplot.net/) | MIT |
| [xUnit](https://xunit.net/), only for the tests | Apache License 2.0 |

The icons in [Icons.axaml](src/Styles/Icons.axaml) are from [Font Awesome 5 Free](https://fontawesome.com/v5/docs/),
with the license CC BY 4.0.

If you give your application to others together with these packages or icons, follow their licenses.
