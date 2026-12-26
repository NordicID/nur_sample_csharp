# Getting Started

This article takes you from an empty computer to a running sample, using Visual Studio,
Visual Studio Code or just the command line. It then shows how to add NurApi to your own project.

## What you need

- A Nordic ID UHF RFID reader connected by USB, serial port or network, and a few RFID tags.
- Windows or Linux. The USB package does not support other systems.
- The [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Visual Studio can install it for you.
- [Git](https://git-scm.com/downloads), or download the repository as a ZIP file from GitHub.

To check which SDKs you have, run:

```sh
dotnet --list-sdks
```

The list must have a version that starts with `10.`.

## Get the samples

```sh
git clone https://github.com/NordicID/nur_sample_csharp.git
cd nur_sample_csharp
```

Each sample has its own folder. The NuGet packages are downloaded on the first build.

The steps below use the console sample. Its folder has a project file (`.csproj`) but no solution file: all the
tools open the project directly. For the desktop application, see
[UI Sample](../samples/02-ui-sample.md#running-the-ui-sample).

## Command line

```sh
cd csharp_dotnet_console_sample
dotnet run
```

## Visual Studio

You need **Visual Studio 2026** (version 18.0 or later). Visual Studio 2022 does not support
applications that target .NET 10.

1. In the Visual Studio Installer, select the **.NET desktop development** workload.
2. Select **File > Open > Project/Solution** and open
   `csharp_dotnet_console_sample/csharp_dotnet_console_sample.csproj`.
3. Press **F5** to build and debug, or **Ctrl+F5** to run without the debugger.

Visual Studio may offer to save a solution file when you close it. The sample does not need one.

## Visual Studio Code

1. Install [Visual Studio Code](https://code.visualstudio.com/) and the .NET 10 SDK.
2. Install the [C# Dev Kit](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csdevkit) extension.
3. Select **File > Open Folder** and open the `csharp_dotnet_console_sample` folder.
4. Open `csharp_dotnet_console_sample.cs` and press **F5**. If you are asked for a debugger,
   select **C#**.

The sample reads commands from the keyboard, so it must run in a terminal. If you cannot type into
the program's output, run `dotnet run` in the terminal of Visual Studio Code instead.

## Check that it works

The sample prints the NurApi version and a menu:

```text
NurApi version 6.0.6.0

Select operation:
1) Discover devices
2) Connect to device
x) Exit
```

Enter `1` to list the readers that were found, then enter the number of your reader. After
`Connected to reader`, the menu shows the reader operations. Continue with
[Console Sample](../samples/01-console-sample.md).

## If the reader is not found

- **USB or serial port:** close other programs that use the reader. Only one program can open the
  port at a time.
- **Linux:** your user needs permission to use the port. On many distributions, such as Ubuntu, add
  yourself to the `dialout` group with `sudo usermod -aG dialout $USER`, then log out and in again.
- **Network:** discovery uses mDNS, which normally works only within the same local network and can be
  blocked by a firewall. If you know the address, use `2) Connect to device` and enter it, for
  example `tcp://192.168.1.100`.

## Use NurApi in your own project

Create a console application and add the packages you need:

```sh
dotnet new console -n MyRfidApp
cd MyRfidApp
dotnet add package NordicID.NurApi.Net
dotnet add package NordicID.NurApi.USBTransport
```

Replace the contents of `Program.cs`. This program connects to a USB reader, runs one inventory and
prints the tags:

```csharp
using NurApiDotNet;

// Register the USB transport once, before connecting
NordicID.NurApi.USBTransport.Support.Init();

using var api = new NurApi();
using var connected = new ManualResetEventSlim();

api.ConnectionStatusEvent += (sender, status) =>
{
    if (status == NurTransportStatus.Connected)
        connected.Set();
};

// Connects to the first USB reader found
api.Connect("usb://autoconnect");
if (!connected.Wait(TimeSpan.FromSeconds(10)))
{
    Console.WriteLine("Reader not found");
    return;
}

api.ClearTagsEx();
api.Inventory();
foreach (var tag in api.FetchTags())
    Console.WriteLine($"{tag.GetEpcString()}  rssi {tag.rssi}");
```

For a network reader, leave out the USB package and the `Init()` line, and connect to an address such
as `tcp://192.168.1.100`.
