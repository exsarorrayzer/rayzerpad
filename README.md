## how to build

you need .NET 8 SDK and Visual Studio 2022+

```bash
cd RayzerPad
dotnet build
```

or just open `RayzerPad.sln` in Visual Studio and hit F5.

## installer

the installer is built with [Inno Setup](https://jrsoftware.org/isinfo.php). the script is `installer.iss` in the project root. to rebuild:

1. publish the app:
```bash
dotnet publish -c Release -r win-x64 --self-contained true -o Publish
```

2. compile the installer with Inno Setup

The installer registers RayzerPad for common text/code file extensions and adds
the install directory to the current user's `PATH`. Open a new terminal after
installation before using the `rayzerpad` command.

## project structure

```
RayzerPad/
├── App.xaml              
├── MainWindow.xaml       
├── MainWindow.xaml.cs    
├── Themes/
│   ├── ThemeManager.cs   
│   └── ThemeResources.xaml
├── Models/
│   ├── TabInfo.cs        
│   └── ThemeColors.cs
├── Properties/
│   └── Settings          
└── installer.iss         
```
- C# / WPF / .NET 8
- Inno Setup for installer


## EXTRA NOTE
https://www.virustotal.com/gui/file/58bd2a10358b50371f55c3e9285a87cd8b5cfccd81b64094287c19cf26fb9045
