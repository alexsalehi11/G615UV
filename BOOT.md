# Install G615UV on the PC

Extract the source ZIP on the supported G615JPR, BIOS 321, i9-14900HX. Start Setup.cmd as a regular user. Press Enter for preview, B for local staging or P for the only installation destination, the Windows EFI system partition. Keep a working Windows Boot Manager entry. An unstable profile can corrupt data.

Choose **P** in G615UV. Review the target and confirm INSTALL PC in the administrator window. Setup checks for a unique Windows GPT EFI system partition, Windows Boot Manager and enough room to leave 64 MiB free. It stages the three files together, checks their hashes and renames the directory into place. It never formats this partition or changes the boot order.

Copying the files does **not** enable automatic startup. If your firmware offers a one-time EFI file picker, choose **EFI/G615UV/uv.efi**. If no picker exists, copying alone does not launch UV. Use only an approved firmware launch method. Keep normal Windows Boot Manager as the default. To stop using UV, boot Windows directly. To remove an unused copy, back it up and remove only the G615UV folder you created after confirming nothing boots from it.

Repeat installation verifies identical files and stops on conflicting images, settings or artwork. Back up earlier versions first. Use the installed manager for profile changes. There is no removable-drive installation or formatting option. The application retains its existing manual boot compatibility.

## Secure Boot and BitLocker

These builds are unsigned. Secure Boot may reject the application. Prefer keeping it enabled and using preview mode or an image approved by your device administrator. We have no verified hidden-menu enrollment procedure for this model. Do not clear Secure Boot keys or the TPM, import someone else's keys or trust an unknown image.

Before changing boot settings, check Device Encryption or BitLocker. Verify access to the [matching recovery key](https://support.microsoft.com/en-us/windows/security/encryption/find-your-bitlocker-recovery-key) on another device, away from the test USB. Boot changes can trigger recovery. Never share the key in an issue. On a managed PC, contact IT.

For a planned test on your own device, follow [Microsoft's BitLocker suspension and resumption guide](https://learn.microsoft.com/en-us/troubleshoot/windows-client/windows-security/suspend-bitlocker-protection-non-microsoft-updates). Suspension temporarily reduces protection. Keep the PC in your possession and check the protection state before each restart because it can resume automatically.

If you choose to temporarily disable Secure Boot, follow the [ASUS illustrated instructions](https://www.asus.com/support/faq/1050047/). With the PC off, hold F2 while powering on. Use F7 for Advanced settings if needed, then Security → Secure Boot → Secure Boot Control → Disabled. Save with F10. Menu names vary. Stop if the controls differ. After testing, remove the USB, restore Secure Boot Control to Enabled and save. Boot Windows normally, check Secure Boot State in msinfo32 and resume BitLocker protection. Verify it is on.

### Secure Boot screenshots

[ASUS example screens](https://www.asus.com/support/faq/1050047/) may differ from your G615JPR firmware.

**1. Open Advanced settings with F7**

![ASUS UEFI step 1 — Open Advanced settings with F7](https://km-ap.asus.com/uploads/PhotoLibrarys/8a53fc79-6a00-4a96-8408-a7e886967aef/20230320162910995_ZH_1.png)

**2. Select Security → Secure Boot**

![ASUS UEFI step 2 — Select Security → Secure Boot](https://km-ap.asus.com/uploads/PhotoLibrarys/8a53fc79-6a00-4a96-8408-a7e886967aef/20230320163108307_ZH_2.png)

**3. Locate Secure Boot Control**

![ASUS UEFI step 3 — Locate Secure Boot Control](https://km-ap.asus.com/uploads/PhotoLibrarys/8a53fc79-6a00-4a96-8408-a7e886967aef/20230320163220279_ZH_3.png)

## Validation boundary

Automated tests use temporary folders, simulated disks and firmware services. They do not format a USB, write to a live system partition, run the ASUS firmware interface or prove that the physical PC boots.
