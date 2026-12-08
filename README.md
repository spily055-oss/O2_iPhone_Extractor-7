# O2 iPhone Extractor

Independent Windows WPF project for inspecting iPhone backups and extracting email addresses and phone-like strings from files in a selected backup directory.

## Included
- WPF desktop UI branded O2.
- Device discovery and device information via bundled `idevice_id.exe` and `ideviceinfo.exe`.
- Full backup workflow via bundled `idevicebackup2.exe`.
- Local recursive scan of text-like files, PLIST files (using bundled `plistutil.exe`), and SQLite databases.
- Email and phone results with occurrence counts, show/hide masking, and copy-all.
- Email candidate normalization: strips directly concatenated UUID prefixes and common trailing URL fragments, then validates local-part/domain syntax before accepting an address.
- Duplicate addresses are grouped case-insensitively and counted rather than shown as repeated rows.
- No ECID registration flow and no calls to the original vendor licensing endpoints.

## Build on Windows
1. Install the .NET 8 SDK.
2. Open `O2_iPhone_Extractor.csproj` in Visual Studio 2022 (or run commands below in PowerShell).
3. Restore packages and build:

```powershell
dotnet restore
dotnet build -c Release
```

To publish a self-contained x64 build:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true
```

## Notes
- The project source is provided; this revision has not been compiled in this workspace because the .NET SDK is unavailable here. Validate the GitHub Actions build before using it.
- Connect the iPhone by USB, unlock it, and accept the Trust prompt on the device. Pairing/trust is still required by Apple's device communication protocol.
- Backups can contain highly sensitive personal information. Scan only devices and backup data you own or are authorized to access. Processing is local; the application does not upload scan results.
- The bundled libimobiledevice utilities and libraries are included from the user's supplied archive. Review their respective licenses before redistribution.
- The original `o2oooo3o.exe` was intentionally not copied into this independent project.


## Rebuild v7 changes
- Email extraction accepts only exact `gmail.com`, `hotmail.com`, `outlook.com`, `yahoo.com`, and `icloud.com` domains.
- Binary/unrecognized files are no longer decoded as arbitrary text, reducing false email and phone matches.
- Domain checkboxes filter the displayed and copied email results.
- Backup creation now follows the manually verified `idevicebackup2 -d -u <UDID> backup <folder>` command (without forcing `--full`).
- Standard output and error are collected asynchronously; backup failures are logged without intentionally closing the WPF window.
