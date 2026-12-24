# G615UV Boot Studio

A Windows editor, a model-specific x64 UEFI application and a CPU emulation test harness. The editor renders boot animations with simulated CPU replies. The firmware component reads a profile at boot, attempts to apply per-core, cluster and cache voltage offsets, verifies the replies and hands off to Windows Boot Manager.

![Eclipse at 75% in the offline renderer with synthetic zero offsets](docs/eclipse.png)

**Start with the offline preview.** The firmware targets the ASUS ROG Strix G16 G615JPR with an Intel Core i9-14900HX and BIOS 321. It is experimental. An unsuitable configuration or firmware error can cause instability, boot failure or data loss. A successful readback does not establish stability. This repository contains no prebuilt EFI, enrollment keys or personal tuning profile.

## BIOS updates

As ASUS releases new BIOS versions for the ROG Strix G16 G615JPR, we plan to publish G615UV compatibility updates here after testing each version.

**Current support: BIOS 321 only.** G615UV skips voltage changes on other BIOS versions. After updating your BIOS, check this page for confirmed support before using the boot application. G615UV does not update itself automatically.

## First run on Windows x64

[Get Boot Studio](https://github.com/alexsalehi11/G615UV/releases/latest) · [Windows checks](https://github.com/alexsalehi11/G615UV/actions/workflows/checks.yml)

Extract the source archive into a writable local folder. Run **Setup.cmd** as a regular user. It offers a private PowerShell 7 download if needed. Press Enter for the editor. Subsequent launches can use **Run-G615UV-Manager.bat**.

The editor also works directly without setup. Run **pwsh -NoProfile -STA -File ./G615UV-Manager.ps1**. It creates missing folders, a zero-offset local profile and the Eclipse design on first use. If the preset is missing it uses the built-in design. It preserves existing data. Invalid existing files are reported instead of being silently replaced.

| Mode | Requirements | Behavior |
| --- | --- | --- |
| Preview | Windows x64 with PowerShell 7 and WPF | Local edits and animated previews only. No system partition access. |
| Build | G615JPR.321, Core i9-14900HX, 24 cores / 32 logical processors | Choose B in setup. Compile locally and stage the program, configuration and matching artwork under Build/Package-…/EFI/G615UV. |
| PC EFI partition | Supported PC with a unique Windows system partition | Choose **P** and confirm the administrative copy. No automatic boot entry. |
| Existing installation | Same target, authorized image and a Windows EFI system partition with an existing G615UV installation | Run **pwsh -NoProfile -STA -File ./G615UV-Manager.ps1 -UseInstalled**. This explicitly requests administrator access. The manager checks the volume and image before enabling synchronization. |

Build mode can download and verify the compiler and headers. To provide your own, pass -ZigPath and -Edk2Path to Setup.ps1. The build uses the current local profile. Rebuild a package after changing the profile or design. Treat generated packages as private.

**Boot safety.** Staging a package does not install a boot entry or activate voltage changes. Setup installs only to EFI/G615UV on the Windows EFI system partition. Local build and preview modes remain available. [Read the PC installation guide, Secure Boot screenshots and BitLocker precautions](BOOT.md). Use an approved boot path and keep independent Windows boot and recovery access. A zero profile specifies zero offsets and is not a request to preserve an existing tune. The app checks CPU topology and firmware policy again at boot. A positive Windows-side match is not proof that the firmware will accept settings.

Existing installations no longer need a hard-coded volume path. Windows must report one unambiguous GPT system partition with a volume GUID. If supplied, G615UV_ESP is an additional pin. A mismatch stops access. The manager never assigns a drive letter. The application does not change security settings or boot order.

**Customize** lets you choose among 20 presets, change colors and layout, adjust animation timing and preview the result. To render a single frame into a new PNG after the setup above:

```powershell
pwsh -NoProfile -STA -File ./Manager/Theme.ps1 -Stage 21 -PreviewPath ./BuildPreview.png
```

## Secure Boot screenshots

These [ASUS reference screens](https://www.asus.com/support/faq/1050047/) illustrate the menu path. Your G615JPR firmware may look different. Before changing settings, [check BitLocker and recovery access](BOOT.md#secure-boot-and-bitlocker).

**1. Open Advanced settings with F7**

![ASUS UEFI step 1 — Open Advanced settings with F7](https://km-ap.asus.com/uploads/PhotoLibrarys/8a53fc79-6a00-4a96-8408-a7e886967aef/20230320162910995_ZH_1.png)

**2. Select Security → Secure Boot**

![ASUS UEFI step 2 — Select Security → Secure Boot](https://km-ap.asus.com/uploads/PhotoLibrarys/8a53fc79-6a00-4a96-8408-a7e886967aef/20230320163108307_ZH_2.png)

**3. Locate Secure Boot Control**

![ASUS UEFI step 3 — Locate Secure Boot Control](https://km-ap.asus.com/uploads/PhotoLibrarys/8a53fc79-6a00-4a96-8408-a7e886967aef/20230320163220279_ZH_3.png)

## Test offline

```powershell
pwsh -NoProfile -STA -File ./Test-Preview.ps1
```

This compiles the desktop renderer, validates the sample and renders every preset at 1280 × 800. Test-Compatibility.ps1 also checks first-run creation, preservation of settings, synthetic hardware mismatches and ambiguous EFI volumes. CI runs the desktop checks and builds the firmware for emulation.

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

This build passed 228 emulated executions, 16 graphics and timing scenarios, and 55 Eclipse scene checks. These runs do not certify any physical computer. Hardware installation and boot testing are outside this release.

## Architecture and recovery

- **src/uv.c** loads the Windows boot manager and coordinates the profile and handoff. If rollback cannot be confirmed, the application returns to firmware.
- **src/config.h**, **src/profile-map.h** and **src/cpu.h** cover input validation, topology and processor handling. Model, BIOS and protection checks are intentional.
- **Manager/** contains the Windows UI and rendering code. **Themes/Presets/** contains example designs. Preview values are simulated.
- The boot receipt uses a single rolling file. A stale timestamp can mean the last boot skipped the app or failed to save a receipt.

Keep a working independent Windows Boot Manager entry and your disk recovery information available privately. Never post keys, full firmware dumps, device identifiers, logs or real partition paths in issues. For contributions, include an emulator reproduction and preserve the hardware checks.

## Licensing

Original code and theme presets use the [MIT license](LICENSE). The raster atlas in src/atlas.h contains glyphs derived from [JetBrains Mono](src/licenses/JetBrainsMono.txt) and [Space Grotesk](src/licenses/SpaceGrotesk.txt) under the SIL Open Font License 1.1. Those licenses continue to apply to the font material. External build and test dependencies retain their own licenses. This is an independent project.
