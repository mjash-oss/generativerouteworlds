# Third-party and input notices

No third-party Unity package binaries, paid assets, fonts, institutional source,
credentials or compiled player are included. Package manifests name dependencies
for the reviewing editor to retrieve under their own terms:

- Unity Editor/native APIs, Input System, Unity Test Framework, built-in modules
  and Unity's Newtonsoft package: Unity/package-specific terms and notices must
  be reviewed in the actual resolved installation.
- Newtonsoft.Json (JSON.NET): MIT license; selected Unity package describes its
  bundled upstream version. No upstream source or DLL is redistributed here.
- NUnit and NUnit3TestAdapter: MIT license; test-only dependencies. Microsoft.NET.Test.Sdk
  is also test-only and subject to its resolved package terms. The optional
  managed harness has not restored them.
- Python tools use the standard library; SHA-256 and length framing do not depend
  on a vendored random-number or serializer framework.

`provenance/inputs/` contains the user's supplied guide and sketches, unchanged,
solely to support independent review of this requested candidate. Those original
materials retain their owners' rights; no new license is asserted over them.
Candidate-generated source, tests and notes are supplied for the user's review
and selective adoption. No third-party compatibility certification, endorsement
or license grant beyond existing applicable terms is asserted.
