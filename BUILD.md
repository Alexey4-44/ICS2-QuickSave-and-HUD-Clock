# QuickSave and HUD Clock 2.5.3-beta

Source for the offline patcher distributed in ICS2_QuickSave_2_5_3_Beta_EN_RU.zip by Alexey444 at https://www.nexusmods.com/internetcafesimulator2/mods/3

## Build from source

1. Use Mono with the C# compiler mcs 6.12.0.199 and the .NET Framework 4.5 profile.
2. Download the [dnlib 4.5.0 NuGet package](https://www.nuget.org/packages/dnlib/4.5.0). Extract lib/net45/dnlib.dll next to QuickSave.cs. The release ZIP also contains that DLL and its MIT license.
3. In a clean directory containing these two files, run the following command. No game files are needed to compile.

```sh
mcs -r:dnlib.dll -out:QuickSave.exe QuickSave.cs
```

## Review

The patcher reads a user-supplied Assembly-CSharp.dll. It accepts a specific Steam Windows 1.2.5 build and a known QuickSave v1 input. For v1 it first restores the original layout in memory and verifies the original hash. It uses dnlib to add quicksave, restoration and HUD logic, checks the new module for SaveManager.QSWrite and writes a new file under QuickSave_v2_5_3. Installation is manual. The patcher does not require network access. No game assembly is included.

Optional test with a legally obtained copy of the supported original file in the build directory

```sh
mono QuickSave.exe Assembly-CSharp.dll
```

## SHA-256 reference values

The hashes identify the release files. Compiler versions and source line endings can affect reproducibility.

```
540e946cb67056e6fe20fbba1979e4784d336cb7654a71badf5db28cde9ed5c2  QuickSave.cs
21ae3e41c93247d6d08c1504f2fe43229f52fbfa63e9775247d1e2ac610dab8e  QuickSave.exe
97ef5328d1d1703924c48d9cd1d45b7227fe3836e116dcded623b6a0dbd52c23  dnlib.dll
1cc4cf95ba73a02d6ce61fb8f098a18f16bb0bb9482963e864be5469bae8912d  Assembly-CSharp.dll
ac61081e2c61c97eb31bc4cb8f8089e6527e4c9cc48edae3120efbb05c4cc03b  QuickSave_v2_5_3/Assembly-CSharp.dll
```
