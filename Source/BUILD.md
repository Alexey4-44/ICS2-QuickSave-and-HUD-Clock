# QuickSave Installer 2.6.3 Beta

Windows Forms, .NET Framework 4.5 or newer, C# 6 or newer.
Game features match QuickSave 2.5.3 Beta. Internet Cafe Simulator 2, Windows Steam build 1.2.5 only.

1. Get dnlib 4.5.0 from https://www.nuget.org/packages/dnlib/4.5.0 and extract lib/net45/dnlib.dll next to the five .cs files. Keep the included MIT notice when distributing dnlib.
2. In a Visual Studio Developer Command Prompt with .NET Framework targeting support, run

    csc /codepage:65001 /target:winexe /out:QuickSaveInstaller.exe /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:dnlib.dll Installer.cs Engine.cs Builds.cs QuickSave.cs Theme.cs

The distributed beta was built with Mono 6.12.0.199 mcs on Linux, using Microsoft.NETFramework.ReferenceAssemblies.net45 1.0.3. Set ref45 to the extracted build/.NETFramework/v4.5 directory, then run in the source folder

    mcs -noconfig -nostdlib -r:ref45/mscorlib.dll -r:ref45/System.dll -r:ref45/System.Core.dll -r:ref45/System.Drawing.dll -r:ref45/System.Windows.Forms.dll -r:dnlib.dll -target:winexe -out:QuickSaveInstaller.exe Builds.cs Engine.cs Installer.cs QuickSave.cs Theme.cs

3. Keep dnlib.dll beside the executable. No game files are required for compilation.

Installer.cs and Theme.cs provide the UI. Engine.cs locates Steam libraries, recognizes known DLLs using Builds.cs, backs up local files and replaces only the selected game DLL. QuickSave.cs builds the same patch as 2.5.3 in memory. No game DLL is distributed. The installer is unsigned.

Validation on Mono used copies of the supported DLL and previous mod builds, simulated library folders and a dummy save. Windows UI and live Steam integration need testing. To test without editing a live installation, use Browse on a separate test Managed directory containing a copy of the original DLL. Check the selected path before confirming. Compare SHA-256 with Builds.cs after installation and removal. The save is copied from the current Windows profile even for a test directory.
