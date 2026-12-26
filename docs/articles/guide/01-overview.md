# Overview

NurApi is the Nordic ID .NET library for UHF RFID readers. This site explains how to set up a
development environment and walks through the C# sample applications in the
[nur_sample_csharp](https://github.com/NordicID/nur_sample_csharp) repository.

For classes, methods and in-depth guides, see the
[NurApi C# API documentation](https://nordicid.github.io/nurapi-md-docs/).

## Where to start

1. [Getting Started](02-getting-started.md): install the tools, then build and run a sample.
2. [Console Sample](../samples/01-console-sample.md): what the sample does and how its code works.
3. [UI Sample](../samples/02-ui-sample.md): how to use NurApi in an application with a window.

## NuGet packages

Every application needs `NordicID.NurApi.Net`. The other packages add ways to connect to a reader.

| Package | Provides | Platforms |
| --- | --- | --- |
| [NordicID.NurApi.Net](https://www.nuget.org/packages/NordicID.NurApi.Net) | The API, network (TCP) connections and network device discovery | Any that supports .NET Standard 2.0 |
| [NordicID.NurApi.USBTransport](https://www.nuget.org/packages/NordicID.NurApi.USBTransport) | USB connections and discovery | Windows, Linux |
| [NordicID.NurApi.SerialTransport](https://www.nuget.org/packages/NordicID.NurApi.SerialTransport) | Serial port connections and discovery | Windows, Linux |
| [NordicID.NurApi.SerialTransport.UWP](https://www.nuget.org/packages/NordicID.NurApi.SerialTransport.UWP) | Serial port connections and discovery | UWP |
| [NordicID.NurApi.Android](https://www.nuget.org/packages/NordicID.NurApi.Android) | Bluetooth LE and USB connections | Android |
| [NordicID.NurApi.iOS](https://www.nuget.org/packages/NordicID.NurApi.iOS) | Bluetooth LE connections | iOS, Mac Catalyst |

## Samples in other repositories

| Repository | Contents |
| --- | --- |
| [nur_sample_windows](https://github.com/NordicID/nur_sample_windows) | WinForms, WPF and UWP |
| [maui_nur_app_template](https://github.com/NordicID/maui_nur_app_template) | .NET MAUI for Android and iOS |
| [fr22_samples](https://github.com/NordicID/fr22_samples) | FR22 reader, including Avalonia UI and Blazor Server |
