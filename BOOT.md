# Install G615UV on the PC

Extract the source ZIP on the supported G615JPR, BIOS 321, i9-14900HX. Start Setup.cmd as a regular user. Press Enter for preview, B for local staging or P for the only installation destination, the Windows EFI system partition. Keep a working Windows Boot Manager entry. An unstable profile can corrupt data.

Choose **P** in G615UV. Review the target and confirm INSTALL PC in the administrator window. Setup checks for a unique Windows GPT EFI system partition, Windows Boot Manager and enough room to leave 64 MiB free. For a new installation it stages the three files together, checks their hashes and renames the directory into place. If Windows hides the partition from Get-Volume, setup checks the exact same volume GUID through Win32_Volume. It never formats this partition or changes the boot order.

Copying the files does **not** enable automatic startup. If your firmware offers a one-time EFI file picker, choose **EFI/G615UV/uv.efi**. If no picker exists, copying alone does not launch UV. Use only an approved firmware launch method. Keep normal Windows Boot Manager as the default. To stop using UV, boot Windows directly. To remove an unused copy, back it up and remove only the G615UV folder you created after confirming nothing boots from it.

Repeat installation verifies the program and leaves the existing profile and artwork intact. For a recognized prior build, P saves the old image in the local Recovery folder and replaces only uv.efi. Unknown or separately signed images are preserved. If you enrolled an image hash, a changed build needs its own approval before booting. The manager can also upgrade recognized versions using Tools → Rebuild. Back up earlier versions first. Use the installed manager for profile changes. There is no removable-drive installation or formatting option. The application retains its existing manual boot compatibility.

## Secure Boot and BitLocker

These builds are unsigned. Secure Boot can reject them. Keep normal Windows Boot Manager available. Do not clear keys, reset the TPM or replace the factory trust databases.

Before changing boot settings, check Device Encryption or BitLocker. Verify access to the [matching recovery key](https://support.microsoft.com/en-us/windows/security/encryption/find-your-bitlocker-recovery-key) on another device, away from the test USB. Boot changes can trigger recovery. Never share the key in an issue. On a managed PC, contact IT.

For a planned test on your own device, follow [Microsoft's BitLocker suspension and resumption guide](https://learn.microsoft.com/en-us/troubleshoot/windows-client/windows-security/suspend-bitlocker-protection-non-microsoft-updates). Suspension temporarily reduces protection. Keep the PC in your possession and check the protection state before each restart because it can resume automatically.

### G615JPR hidden menu

![G615JPR extended Security menu and the two enrollment options](docs/secure-boot.svg)

Both BIOS 320 and 321 contain two Security screens. The extended path is **G615Setup → 1 (Hidden BIOS menus) → Security → Secure Boot**. Look for **Secure Boot Mode**. If you see **Secure Boot Control** alone, you are on the standard ASUS page. Do not use Reset To Setup Mode to try to expose more options.

**Getting into the launcher.** An unsigned G615Setup cannot authorize itself before it runs. If firmware refuses it, use an already trusted route or, on your own PC after the recovery checks above, follow [ASUS guidance](https://www.asus.com/support/faq/1050047/) for temporary testing. In regular firmware setup, use Security → Secure Boot → Secure Boot Control → Disabled only if that control is present. Save and restart. Keep physical control of the PC and use only media you trust.

In the extended menu, **Secure Boot Mode → Custom** makes **Key Management** available when firmware policy allows. Custom mode and disabling Secure Boot are separate settings. Record the current settings first. If a prompt proposes clearing, replacing or resetting keys, cancel. Treat database edits as persistent even before leaving Setup.

### Choose one trust scope

- **One unsigned build.** In Key Management choose **Enroll Efi Image**. Select the volume containing the reviewed `EFI/G615UV/uv.efi` and confirm only that image. If the picker cannot see the intended partition, use a byte-identical copy on accessible FAT32 media. The firmware calculates the PE/COFF image hash for the allowed database (db). A changed image may need fresh enrollment. A plain file checksum is not the enrollment input.
- **Your own signed builds.** Only if you already sign the EFI application, look for **Key Management → Authorized Signatures (db) → Append → Public Key Certificate**. Select the public X.509 certificate in DER format matching the signer. The file picker and format question may appear in either order. Never place the private key on the stick. This extends trust to other images signed by that key. Importing a certificate alone cannot authorize this unsigned build. Leave PK, KEK and dbx alone. [Microsoft guidance on Secure Boot keys](https://learn.microsoft.com/windows-hardware/manufacture/desktop/windows-secure-boot-key-creation-and-management-guidance?view=windows-11).

**After testing**, remove the USB, restore Secure Boot Control to Enabled if changed and save. Avoid accepting a factory-key reset when leaving Custom mode. Boot Windows normally, check Secure Boot State in msinfo32, resume BitLocker and verify protection is on. If the image is refused, use normal Windows Boot Manager and verify the entry before trying again.

**Evidence.** The G615JPR 320 and 321 Setup forms link Security (0x2714) → Secure Boot (0x2972) → Key Management (0x297C). Both include Enroll Efi Image. The separate ASUS branch is 0x2A77 → 0x2A9D → 0x2AA1. The certificate actions are firmware dialog labels whose runtime sequence has not been tested here. This is a menu map, not a photograph. G615UV still requires BIOS 321.

## Validation boundary

Automated tests use temporary folders, simulated disks and firmware services. They do not format a USB, write to a live system partition, run the ASUS firmware interface or prove that the physical PC boots.
