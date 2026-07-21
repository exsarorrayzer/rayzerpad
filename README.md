# RayzerPad

a minimal text editor i built because i was tired of bulky editors for quick edits. started as an electron project, rewrote the whole thing in C# WPF because i wanted it to feel native on Windows.

## what it does

- tabs, file open/save/save as, find & replace — all the basics
- 11 themes (dark, light, nord, dracula, monokai, etc.) with smooth animated transitions
- 7 monospace font options, saved between sessions
- line numbers, status bar with cursor position
- ctrl+x cuts the whole line if nothing is selected
- ctrl+g goes to a specific line
- keyboard shortcuts: ctrl+s, ctrl+n, ctrl+o, ctrl+w, ctrl+f, ctrl+h
- frameless window with custom titlebar
- opens text and code files from the Windows "Open with RayzerPad" context menu
- command-line support: `rayzerpad file.txt` or `rayzerpad file1.json file2.md`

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
├── App.xaml              — application entry
├── MainWindow.xaml       — all the UI
├── MainWindow.xaml.cs    — editor logic, tabs, shortcuts
├── Themes/
│   ├── ThemeManager.cs   — 11 themes + smooth color animation
│   └── ThemeResources.xaml
├── Models/
│   ├── TabInfo.cs        — tab state
│   └── ThemeColors.cs
├── Properties/
│   └── Settings          — persisted user preferences
└── installer.iss         — Inno Setup script
```

## tech stack

- C# / WPF / .NET 8
- Inno Setup for installer

## license

MIT

## author

Rayzer

## EXTRA NOTE
https://www.virustotal.com/gui/file-analysis/YTg2OTc4YjAzNjBlZGI2ZjhmN2YxMWNmYzk5ZGY3N2Q6MTc4NDI5MDc5MQ==
you can build the project using visual studio there is no malware or any that type of stuff
