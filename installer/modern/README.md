# Packaging revision 2

The fork uses NSIS 3 for the Windows x64 setup. The upstream installer files remain separate. Use an empty staging directory outside the repository.

1. Extract the upstream BCUninstaller 6.3 portable distribution into `bin/publish-AnyCPU-net8.0` in the staging directory. The folder should contain BCUninstaller.exe directly.
2. Build the fork's BulkCrapUninstaller project in Release mode with the .NET 8 SDK and Windows MSBuild. Copy `BCUninstaller.dll`, `KlocTools.dll` and `ObjectListView.dll` from the Release output over the corresponding portable files. Add `ModernUI.txt` and `Theme-Gallery.html` from this folder.
3. Copy `Setup.nsi` and `files.nsh` to the staging directory. Copy the repository's `installer/assets/logo.ico` to the same relative path there. The uninstall manifest in files.nsh is specific to this payload. Review it whenever the file list changes.
4. Save Microsoft's Windows Desktop Runtime 8.0.30 x64 installer as `dotnet.exe` in the staging directory. Verify SHA-256 `8bd710afa5de396c9eb2a3b68d00279b7b9aca372a2443e9acd4f48ffdef3f2d` before building.
5. Run `makensis Setup.nsi` there. The output is unsigned. Builds can differ in timestamps and assembly metadata.

The Windows setup workflow checks a specific release. When publishing a new revision, update the URL and SHA-256 in tests/windows/install.ps1 and the installed DLL hash in .github/workflows/windows-setup.yml.
