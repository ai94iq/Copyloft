# Release checklist

`Version` in `Directory.Build.props` is always the next unreleased version, so a local build never
carries the number of a published MSI.

1. Move CHANGELOG `Unreleased` entries under the new version heading with today's date, and add
   that heading to the CHANGELOG `Contents` list.
2. Run `package.bat` and test the MSI on Windows 10 22H2 and Windows 11 as a standard user: fresh
   install, upgrade from the previous release MSI, launch, uninstall (user data must remain),
   downgrade blocked. Uninstall this local build afterwards: the CI build of the same version
   installs beside it rather than over it. On Linux run `package.sh` and install the `.deb`
   (Ubuntu) and `.rpm` (Fedora): launch, copy, `copyloft --toggle`, uninstall. On a Mac, if one is
   available, check the CI `.dmg`: menu-bar icon, a copy, the shortcut.
3. Commit `repo: build: release vX.Y.Z` with the changelog summary in the body.
4. Tag and push: `git tag -a vX.Y.Z -m "vX.Y.Z"`, then `git push origin vX.Y.Z`.
5. Bump `Version` to the next patch and commit `repo: build: start vX.Y.Z+1`.

On the tag, CI checks it against `Version`, runs `package.bat`, fails if any bundled file has a
lower version than in the previous release's MSI (`installer/Compare-FileVersions.ps1`), then
creates a draft release with the MSI, adds the Linux and macOS packages, publishes it, and submits
the published MSI to winget ([winget.md](winget.md)). Immutable releases are on, so a published
release never changes: a fix ships as a new version.

Signing `Copyloft.exe` and the MSI is optional; CI publishes unsigned builds.
