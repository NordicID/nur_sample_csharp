# Sample applications for NordicID NurApi C# library

## NurApi framework

The NurApi library is API framework in between your application and the physical RFID reader hardware. Different transports can be used for communication with the reader device.
''DeviceDiscoverer'' is used for enumerating the devices that can be used with the ''NurApi'.

## Supported platforms and transports
- **NordicID.NurApi.Net**
	- Common multiplatform .NET Standard 2.0 library
	- Provides tcp/ip transport and mdns device discovery
- **NordicID.NurApi.Android** 
	- Provides Android device Bluetooth LE transport and discovery
	- Can be used with .NET MAUI, Blazor, xamarin frameworks
- **NordicID.NurApi.SerialTransport**
	- Multiplatform .NET Standard 2.0 library, uses System.IO.Ports assembly
	- Provides serial port transport and discovery
- **NordicID.NurApi.USBTransport**
	- .NET Standard 2.0 library for Windows and Linux
	- Provides USB transport and discovery
- **NordicID.NurApi.SerialTransport.UWP**
	- Library for windows UWP apps
	- Provides serial port transport and discovery

## Documentation
- [Getting started and sample guides](https://nordicid.github.io/nur_sample_csharp/): how to set up Visual Studio or VS Code, and how the samples work
- [NurApi C# API documentation](https://nordicid.github.io/nurapi-md-docs/): classes, methods and in-depth guides

The guides are Markdown files in [docs/articles](docs/articles). To add an article, for example for a new sample,
add a numbered file such as `docs/articles/samples/03-my-sample.md`; it is added to the site automatically.
To preview the site (needs Python 3.8 or newer):

```
python scripts/build_docs.py
python -m http.server -d docs/output
```

## Samples
- Simple multiplatform console app
	- [csharp_dotnet_console_sample](csharp_dotnet_console_sample)
- Desktop application with a graphical user interface: inventory, settings with Gen2X, tag access and diagnostics
	- [csharp_dotnet_ui_sample](csharp_dotnet_ui_sample)
- AvaloniaUI for FR22 (multiplatform) sample
	- https://github.com/NordicID/fr22_samples/tree/master/5.%20AvaloniaUISample
- BlazorServerSample for FR22 (multiplatform) sample
	- https://github.com/NordicID/fr22_samples/tree/master/6.%20BlazorServerAppSample

## License

[MIT](LICENSE). The packages that the samples use have their own licenses.
