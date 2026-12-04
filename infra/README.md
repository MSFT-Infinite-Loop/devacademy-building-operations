# Infrastructure

- `api.Dockerfile`: multi-stage image for the API (non-root, chiseled runtime). The build context is the repository root, for example `podman build -f infra/api.Dockerfile -t infinite-loop-api .`
- The local Compose file is [`compose.yaml`](../compose.yaml) at the repository root, so one command starts the stack: `podman compose up -d --build`. Its PostgreSQL and Valkey images match the ones the CI skeleton uses.
- Hosting, CI/CD, and infrastructure-as-code decisions are TBD. Azure hosting is separate from the decision to use GitHub for source control and planning.
