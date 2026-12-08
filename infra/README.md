# Infrastructure

- `api.Dockerfile`: multi-stage image for the API (non-root, chiseled runtime). The build context is the repository root, for example `podman build -f infra/api.Dockerfile -t infinite-loop-api .`. The same image runs the API and the one-shot `migrate --seed` command.
- `Caddyfile`: the local single HTTPS origin (`https://localhost:8443`). It sends `/api/*` to the API container and everything else to the Next.js dev server on the host. Details in [`src/api/README.md`](../src/api/README.md).
- The local Compose file is [`compose.yaml`](../compose.yaml) at the repository root, so one command starts the stack: `podman compose up -d --build`. Its PostgreSQL and Valkey images match the ones the CI skeleton uses.
- Hosting, CI/CD, and infrastructure-as-code decisions are TBD. Azure hosting is separate from the decision to use GitHub for source control and planning. Whether Azure Container Apps ingress can provide the same single origin is an open hosting question.
