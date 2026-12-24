# G615UV Boot Studio

A Windows editor, a model-specific x64 UEFI application and a CPU emulation test harness. The editor renders boot animations with simulated CPU replies. The firmware component reads a profile at boot, attempts to apply per-core, cluster and cache voltage offsets, verifies the replies and hands off to Windows Boot Manager.

![Eclipse at 75% in the offline renderer with synthetic zero offsets](docs/eclipse.png)

**Start with the offline preview.** The firmware targets the ASUS ROG Strix G16 G615JPR with an Intel Core i9-14900HX and BIOS 321. It is experimental. An unsuitable configuration or firmware error can cause instability, boot failure or data loss. A successful readback does not establish stability. This repository contains no prebuilt EFI, boot installer, enrollment keys or personal tuning profile.

## BIOS updates

As ASUS releases new BIOS versions for the ROG Strix G16 G615JPR, we plan to publish G615UV compatibility updates here after testing each version.

**Current support: BIOS 321 only.** G615UV skips voltage changes on other BIOS versions. After updating your BIOS, check this page for confirmed support before using the boot application. G615UV does not update itself automatically.

## Try the editor without touching the boot partition

Use Windows with PowerShell 7 and the desktop WPF libraries. In a fresh checkout, run the following from the repository root. The copy commands leave any existing local files alone.

```powershell
if (!(Test-Path ./uv.cfg)) { Copy-Item ./uv.cfg.example ./uv.cfg }
if (!(Test-Path ./Themes/Current.json)) { Copy-Item ./Themes/Presets/Eclipse.g615theme ./Themes/Current.json }
pwsh -NoProfile -STA -File ./G615UV-Manager.ps1 -LocalOnly
```

The included launcher also selects local mode. The sample contains fourteen zero values for previewing graphics. Never assume a profile is safe to boot. The manager has no default system volume. Live synchronization requires an existing installation and an explicit local volume pin; no installer is provided.

**Customize** lets you choose among 20 presets, change colors and layout, adjust animation timing and preview the result. To render a single frame into a new PNG after the setup above:

```powershell
pwsh -NoProfile -STA -File ./Manager/Theme.ps1 -Stage 21 -PreviewPath ./BuildPreview.png
```

## Test offline

```powershell
pwsh -NoProfile -STA -File ./Test-Preview.ps1
```

This compiles the desktop renderer, validates the sample and renders every preset at 1280 × 800. The Windows CI job runs this check. It does not execute the firmware.

### Firmware build and emulator

Use Zig 0.13.0 and the MdePkg headers from [EDK II stable 202502](https://github.com/tianocore/edk2/tree/edk2-stable202502). Set `G615_ZIG` to the full compiler executable path and `G615_EDK2` to the directory containing MdePkg. Build as an ordinary user in PowerShell 7. The output stays in Build.

```powershell
$image = & ./src/Build.ps1
python -m venv .venv
$python = './.venv/Scripts/python.exe'
& $python -m pip install -r ./src/tests/requirements.txt
& $python -B ./src/tests/suite.py $image.Path
& $python -B ./src/tests/graph-tests.py $image.Path
pwsh -NoProfile -STA -File ./Test-Scene.ps1 -Image $image.Path -Python $python
```

Use 64-bit Python 3.13 on Windows. The emulator provides synthetic hardware responses and mock firmware services. The scene test uses nonzero synthetic data because the rejection tests require a change to be attempted. Never use those test inputs as a boot profile.

The first public source build passed 223 emulated executions, 16 graphics and timing scenarios, and 55 Eclipse scene checks. These runs do not certify any physical computer. Hardware installation and boot testing are outside this release.

## Architecture and recovery

- **src/uv.c** loads the Windows boot manager and coordinates the profile and handoff. If rollback cannot be confirmed, the application returns to firmware.
- **src/config.h**, **src/profile-map.h** and **src/cpu.h** cover input validation, topology and processor handling. Model, BIOS and protection checks are intentional.
- **Manager/** contains the Windows UI and rendering code. **Themes/Presets/** contains example designs. Preview values are simulated.
- The boot receipt uses a single rolling file. A stale timestamp can mean the last boot skipped the app or failed to save a receipt.

Keep a working independent Windows Boot Manager entry and your disk recovery information available privately. Never post keys, full firmware dumps, device identifiers, logs or real partition paths in issues. For contributions, include an emulator reproduction and preserve the hardware checks.

## Licensing

Original code and theme presets use the [MIT license](LICENSE). The raster atlas in src/atlas.h contains glyphs derived from [JetBrains Mono](src/licenses/JetBrainsMono.txt) and [Space Grotesk](src/licenses/SpaceGrotesk.txt) under the SIL Open Font License 1.1. Those licenses continue to apply to the font material. External build and test dependencies retain their own licenses. This is an independent project.
