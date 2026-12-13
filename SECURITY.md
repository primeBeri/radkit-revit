# Security policy

## Supported versions

Security fixes go into the latest RAD·kit 1.x release. Update to it before you report a problem, if you can.

| Version | Supported |
|---|---|
| 1.x, latest release | Yes |
| Older 1.x releases | No: update to the latest |
| 0.9.x (preview) | No |

## Reporting a vulnerability

**Please do not open a public issue for a security problem.** Report it privately through GitHub instead: on this
repository's **Security** tab, choose **Report a vulnerability**
([direct link](https://github.com/primeBeri/radkit-revit/security/advisories/new)). Only the maintainers can read the
report.

Include what you can of:

- the RAD·kit version (**RAD·kit › About**) and the Revit version and year;
- what an attacker needs (write access to a share, a crafted module zip, a local account) and what they gain;
- the steps to reproduce it, and a proof of concept if you have one;
- whether you want to be credited, and how.

We will confirm we have received it, keep you told what we find, and agree a disclosure date with you once a fix is
ready. A fix is published as a new release, with a GitHub security advisory describing it.

A module written by someone else is outside this policy: report a problem in it to its author. If the problem is in
how RAD·kit loads or updates modules, report it here.

## What is by design

RAD·kit 1.0 trusts more than you might expect, on purpose. The [trust model](docs/trust-model.md) sets out what it
trusts and why, and how administrators can narrow it. In short:

- RAD·kit and every module run with the user's full rights inside Revit.
- Every configured update source is trusted: anyone who can write to it can install code for its users.
- 1.0 is not signed, and checks no module signature or file hash.
- The logs and the diagnostics report hold the user's name and local paths.

A report that one of these is possible is not a vulnerability. A way round the protections RAD·kit does have is: for
example, a module zip that writes outside its module's folder, a machine config honoured although a user can change
it, or an update applied in place of a different module.
