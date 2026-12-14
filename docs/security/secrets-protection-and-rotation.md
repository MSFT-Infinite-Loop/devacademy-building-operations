# Secrets protection and rotation procedure

This runbook defines how this repository prevents secret leaks, proves coverage for issue #17, and responds quickly if a secret is exposed.

## Requirement mapping

| Requirement | Coverage |
| --- | --- |
| SEC-08 (secrets in approved stores only) | Approved secret-store policy + CI/local enforcement in this runbook |
| OPS-C06 (automated secret scanning) | `.github/workflows/secrets-scan.yml` + `.gitleaks.toml` |
| BLK-09 (incident response readiness) | Immediate revoke/rotate procedure below |

## Approved secret stores and patterns

Only these storage locations are allowed for sensitive values:

1. **GitHub repository secrets / environment secrets** for CI and deployment pipelines.
2. **Azure Key Vault** for cloud runtime secrets (recommended for production services).
3. **Local developer secret stores** (for example: shell session env vars, OS keychain, `.env.local` files ignored by git).

Never commit secrets to tracked files, workflow YAML, Dockerfiles, or issue/PR comments.

## Preventive controls

### CI controls (`.github/workflows/secrets-scan.yml`)

The workflow enforces four checks:

1. **Seeded self-test job:** verifies the scanner actually catches a synthetic secret and fails with exit code `1`.
2. **Pre-commit hook self-test job:** verifies the real `.githooks/pre-commit` behavior for both a clean staged file and a synthetic staged secret.
3. **Repository scan job (PR/push):** scans current repository content in directory mode (`--no-git`) on every PR/push to `preview` and `main`.
4. **Full-history scan job (scheduled/manual):** scans complete git history weekly and on manual dispatch for evidence.

Any detected secret causes the workflow job to fail and uploads a SARIF artifact for triage.

### Local pre-commit control (`.githooks/pre-commit`)

The hook scans staged content before commit so leaks are blocked early.

1. Install gitleaks (example options):
   - Windows: `winget install gitleaks.gitleaks`
   - macOS: `brew install gitleaks`
   - Linux: use distro package manager or install from release archive.
2. Enable repo hooks:
   ```bash
   git config core.hooksPath .githooks
   ```
3. Ensure the hook is executable:
   ```bash
   chmod +x .githooks/pre-commit
   ```

If gitleaks is missing, the hook fails closed and blocks the commit.

## Evidence collection procedure (issue #17)

For PR evidence, include links or screenshots of:

1. A successful **Seeded secret detection self-test** job.
2. A successful **Pre-commit hook self-test** job.
3. A successful **Repository secret scan (PR/push)** run for the branch.
4. A successful **Full-history secret scan** run (manual or scheduled), plus artifact name `gitleaks-full-history-scan`.

## Container image secret inspection

No deployable images are currently produced in this repository. When image builds are introduced, add image-layer secret scanning as a mandatory gate (for example, Trivy secret scan) and attach the report as release evidence.

## Immediate revoke/rotate response (if a secret leak is detected)

Treat every confirmed leak as a security incident.

1. **Contain immediately:** disable or revoke the exposed credential/token.
2. **Rotate:** generate a replacement secret in the approved store (GitHub Secrets or Key Vault).
3. **Purge traces:** remove leaked value from code/config, force-push scrubbed history only when approved by repo owners, and close accidental exposures in logs/comments.
4. **Validate clean state:** rerun repository and full-history scans until both pass.
5. **Document incident:** capture what leaked, impact window, rotation timestamp, and prevention improvements in the security evidence trail.
