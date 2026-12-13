---
id: decision-003
title: 'OD-2: ship 1.0 unsigned; public code signing is a post-1.0 goal'
date: '2026-12-06T23:47:31Z'
status: accepted
---
## Context

<!-- SECTION:CONTEXT:BEGIN -->
V1-04 (Must) required a publicly trusted certificate. Azure Artifact Signing (formerly Trusted Signing) needs organisation validation, because UK individuals are not eligible. Certum signs only on a local hardware token. SignPath needs a public repository.
<!-- SECTION:CONTEXT:END -->

## Decision

<!-- SECTION:DECISION:BEGIN -->
1.0 ships unsigned. Development and testing keep the self-signed certificate plumbing (radkit.signing.local.props), which removes the trust prompt locally. After 1.0, pursue free signing (SignPath Foundation, once the repository is public) or sponsored commercial signing.
<!-- SECTION:DECISION:END -->

## Consequences

<!-- SECTION:CONSEQUENCES:BEGIN -->
- V1-04 is downgraded from Must to Post-v1 by this decision. TASK-114 moves to Post-v1.
- N-48's user and admin documents, and the release notes, explain Revit's unsigned add-in prompt and the "Always Load" choice.
- The rc.1 signing gate (06 §8.1 #5) and owner steps 06 §7.3 #3 and #17 are removed.
- N-61 (verify the staged Core's publisher) stays Post-v1.
<!-- SECTION:CONSEQUENCES:END -->

## Alternatives

<!-- SECTION:ALTERNATIVES:BEGIN -->
- Azure Artifact Signing as an organisation (about US$9.99/month, signs in CI).
- Certum open-source certificate (local signing only).
- SignPath Foundation (free; needs a public repository).
<!-- SECTION:ALTERNATIVES:END -->

