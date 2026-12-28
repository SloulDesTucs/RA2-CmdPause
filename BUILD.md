# Build and release

Install Windows, the .NET Framework C# compiler, and the 32-bit MinGW GCC toolchain with mingw32-make. Add the toolchain bin directory to PATH, then run:

    ./scripts/build.ps1

The output is in build/. The launcher and native helpers are compiled from the source in this repository. The two cnc-ddraw directories contain the modified sources used for each game profile.

GitHub Actions runs the same build and uploads the output as an artifact. Releases should use the artifact from a successful build of the release commit.

See [Code signing policy](source/CODE_SIGNING_POLICY.txt) for signing information. The original user guide and its formatting are in README.txt.
