# Contributing to G615UV

## Reproduce first

Include the editor version, Windows and PowerShell versions, BIOS revision and whether this is preview, build or installed mode. Prefer simulated cases to physical testing.

Open an issue with the smallest example you can share. Leave out usernames, full paths, serial numbers, recovery keys, real logs and private data. For a security issue, use GitHub private vulnerability reporting when available.

## Change and test

1. Start a branch from main. Keep unrelated changes separate.
2. Add a test for the behavior you changed, including a failure case where possible.
3. Run `pwsh -NoProfile -STA -File ./Test-Compatibility.ps1` and `pwsh -NoProfile -STA -File ./Test-Preview.ps1`. See the README for prerequisites.
4. Describe the observable change, your test environment and any untested cases in the pull request. Please leave generated files out of Git.

Keep all target checks and failure paths intact. Never commit firmware dumps, private configuration, signing keys or generated images. No hardware changes are required to contribute.
