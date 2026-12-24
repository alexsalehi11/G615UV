G615UV / Studio 5.2 offline regression tests

Use a Python 3 environment with the packages in requirements.txt. Run from this folder.

  python -B suite.py <path-to-efi>
  python -B graph-tests.py <path-to-efi>
  python -B scene-tests.py <path-to-efi> <path-to-skin> <matching-cfg>

The tests execute the compiled EFI in a CPU emulator. They use a simulated system
partition and CPU replies. The fixture is generated in memory from synthetic values. Pass the path to
an updated EFI file as the first argument to test that image before deployment.
Set G615UV_TEST_FRAMES to 1 to also write raw BGRX display frames here.
Pass a Studio 5.2 Eclipse package and its matching profile to test the
full-screen eclipse handoff. An optional fourth argument can be a small
2150 ms custom-duration package built with the same profile, to exercise
the additional valid-CRC structural tests. Include a small Normal-speed
Eclipse package and matching configuration in a separate run to test
the expansion data bounds directly. All hardware and file services are
emulated. The test harness does not use the physical system partition.
