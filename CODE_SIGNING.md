# Code signing policy

The 1.7.0 prerelease has no public signing authorization. Windows packages are unsigned. Mac packages use an ad hoc signature for local validation and have no Developer ID or notarization.

**Proposed responsibilities, pending owner confirmation**

- DarkRafas maintains the source and reviews outside contributions. Changes to CI, dependency pins, distribution and credentials require explicit review.
- DarkRafas is the proposed sole signing approver. Each request requires manual approval. Signing and publication are separate decisions.
- Require MFA for repository and signing access. Keep signing credentials outside the repository and build artifacts.

Only sign LimitLoom artifacts traced to reviewed source and an approved build. Verify product names and versions before signing. Exclude third-party components including codex.exe from LimitLoom signing requests. Verify signatures again after packaging.

We plan to request SignPath Foundation review for Windows. No approval, certificate or signing service is in place. Verify the provider, product name and version of each signed release. Never treat an unsigned preview as a signed release.

[Privacy policy](PRIVACY.md) · [Third-party notices](THIRD_PARTY_NOTICES.md) · [Release checks](BUILD.md)
