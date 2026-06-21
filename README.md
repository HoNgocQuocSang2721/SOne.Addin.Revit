# SOne.Addin.Revit

Ribbon renderer for Revit, built on the host-independent [`SOne.Addin`](https://github.com/HoNgocQuocSang2721/SOne.Addin) layout package.

The adapter resolves Autodesk API types at runtime, so CI does not require Revit to be installed.

The core framework is consumed as `PackageReference Include="SOne.Addin"`; this repository does not reference or checkout the core project.

Every push to `main` creates a NuGet artifact. A tag such as `v1.1.0` publishes `SOne.Addin.Revit` to GitHub Packages.
