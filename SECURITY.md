# Security policy

Hecate is at an early stage: its API changes without notice and its packages are pre-releases. Fixes land in `develop`
and go out in the next release, and earlier ones are not patched.

## Reporting a vulnerability

Do not open a public issue. Report it in private, through
[a new security advisory](https://github.com/baliestri/hecate-framework/security/advisories/new) or by email to
<me@baliestri.dev>.

Say which module it is in, the commit, what someone can do with it, and the smallest steps that reproduce it. A file, or
the bytes of a message, that cause it help a lot.

The project has one maintainer. Reports are answered as time allows, with no deadline and no reward. Give it time to be
fixed before telling others, and say whether you want to be credited.

## Scope

The modules, in `src/Hecate.*`. The showcases, in `src/prototype`, are examples and not software to run in production.

These limits are known and documented, so they are not vulnerabilities:

- The network module does no authentication, and its server has no encryption and does not verify the path or the
  `Origin` header of who connects. See [on the internet](wiki/Network.md#on-the-internet).
- A font that was changed on purpose can end the program. Load only [fonts](wiki/Assets.md#fonts) that you trust.
