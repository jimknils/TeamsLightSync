# TeamsLightSync

Early, **untested** Windows 11 prototype to map simulated Microsoft Teams presence states to colors on Windows Dynamic Lighting (HID LampArray) devices. Initially intended for Fractal Design Scape.

**Status: v0.2 development preview, not a production release.** This version does **not** read Teams presence or authenticate to Microsoft Graph. The current goal is to test WDL device discovery and manual RGB control.

## Features
- Discover Windows Dynamic Lighting devices and rescan every 5 seconds.
- Select a device, apply colors and adjust brightness.
- Simulate Available, Busy, Meeting, Call, DND, Away, BRB and Offline.
- System tray icon and diagnostic output.
- Best-effort exception log: `%LOCALAPPDATA%\TeamsLightSync\errors.log`.

## Build
Requires Windows 11 and .NET 8 SDK. From the repository root:

```powershell
dotnet run --project src/TeamsLightSync/TeamsLightSync.csproj
```

For a release build:

```powershell
dotnet publish src/TeamsLightSync/TeamsLightSync.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The GitHub Actions workflow compiles the project and uploads an **unsigned** build artifact. It is not a signed installer or trusted release.

## Important limitations
- **Smart App Control may block the unsigned executable**, including when launched from VS Code or `dotnet run`. Do not disable security protections just to run this preview.
- No Graph API, credentials or corporate account access. Any future integration will use a separately approved Entra app and delegated `Presence.Read`.
- Unpackaged desktop apps may lose lighting priority in the background. The tray icon does not solve this.
- ASUS and Glorious integrations are not implemented.
- No guaranteed restoration of previous RGB effects.
- Not yet tested on actual Scape hardware; successful compilation does not establish runtime compatibility.

## Security
No elevated privileges, telemetry, network requests, tokens or secrets are used by this prototype. Do not commit secrets or certificates. Please report security issues privately to the maintainer rather than opening a public issue containing sensitive details.

## Roadmap
1. Validate CI compilation and headset behavior using an approved/signed build.
2. Add packaged Windows app identity for background lighting priority.
3. Add opt-in Microsoft Graph presence connector after tenant approval.
4. Investigate additional device backends.

## License
MIT. See [LICENSE](LICENSE).
