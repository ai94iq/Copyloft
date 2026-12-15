# Publishing to winget

The three manifests in `packaging/winget/` are templates. On each `v*` tag the release workflow
fills in the version, installer URL, SHA256 and product code from the published MSI and, with the
repository secret `WINGET_TOKEN` (a classic token with `public_repo`), submits them to
[microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) with `wingetcreate`. After the
pull request merges, `winget install ai94iq.Copyloft` serves the new version.

## Manual submission

Without the secret, or to retry (the release is already published, so download its MSI):

1. Download the release MSI; take its SHA256 with `winget hash <msi>` and its product code with
   `wingetcreate update` or Windows Installer COM.
2. Set `PackageVersion`, `InstallerUrl`, `InstallerSha256`, `ProductCode` and `ReleaseNotesUrl` in
   the three files.
3. Submit: `wingetcreate submit --prtitle "New version: ai94iq.Copyloft version X.Y.Z" --token <token> packaging\winget`,
   or copy the files into `manifests/a/ai94iq/Copyloft/<version>/` in a fork and open a pull request.
