# Building Operations web

This frontend implements the local walking-skeleton flow in [#59](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/59): sign in, see **My access**, and sign out. It follows the [walking-skeleton spec](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/34) and the [frontend ADR](../../docs/adr/ADR-Frontend-Framework.md) without changing their decision status.

## Run locally

Use Node.js 26 LTS and npm. From this directory:

```text
npm ci
npm run dev
```

Open <http://127.0.0.1:3000/sign-in> for layout development. This loopback HTTP server is not the sign-in entry point.

### Test sign-in over local HTTPS

1. Start the API, database, seed, and Caddy using the [backend setup instructions and pinned revision](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/blob/f7f764e8ee4ac6b095af973a220fe7c1b7ef41d3/src/api/README.md#run-the-stack). Use only those synthetic accounts.
2. From this directory run `npm run dev:proxy`. This opt-in command listens on all interfaces at port 3000 so the local proxy container can reach Next.js. If port 3000 is already in use, it fails rather than starting on a port Caddy isn't using. Use it on a trusted network and stop it when finished. If Podman cannot reach the host by its default name, follow the backend README's `WEB_UPSTREAM` instructions.
3. Open <https://localhost:8443/sign-in> with the local Caddy certificate verified. Sign in, check the role and scope on **My access**, then sign out. Reopening `/my-access` must redirect to `/sign-in`.

The server-side `/api/v1/me` read defaults to `http://127.0.0.1:5080` during development. A production-mode server needs an explicit `API_INTERNAL_ORIGIN` in its environment, and `npm start` still binds to loopback by default. This is a server-only origin, not a browser URL. Plain HTTP is only accepted for loopback; a non-loopback origin must be HTTPS. Hosting and trusted forwarding rules are separate decisions.

### Checks

```text
npm run test:auth
npm run format:check
npm run lint
npm run typecheck
npm run build
```

`npm start` serves the production build. `test:auth` checks the frontend contract and auth request behavior without a server; it does not replace the real HTTPS smoke test. These scripts are available for CI integration; this change does not configure CI.

Local [#59](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/59) verification (14 December 2026): Playwright ran through Caddy against backend `f7f764e`. All four synthetic roles could sign in, see their own access, and sign out. Signed-out visits redirected, keyboard input worked, invalid credentials returned a generic error, and an antiforgery rejection left the session active and required an explicit retry. On 15 December, the manual Resident check showed Unit 4B and redirected to sign-in when revisiting **My access** after sign-out. Neither check was hosted or run in CI, and neither was a full accessibility test.

## Integration boundary

The [pinned auth OpenAPI](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/blob/f7f764e8ee4ac6b095af973a220fe7c1b7ef41d3/src/api/InfiniteLoop.Api/openapi/v1.json) describes the four endpoints used here. The frontend types the small part of that contract it consumes and validates the personalized response at runtime. Email follows the current API contract, not a final sign-in identifier decision.

The browser sends sign-in and sign-out straight to the API with a fresh antiforgery token before each write. Next.js does not relay those writes or read the session cookie in browser code. Its server reads **My access** using only the requesting user's session, with caching disabled. The API remains responsible for authorization. No passwords, session values, or antiforgery tokens are stored by the frontend.

Next.js does not forward a client address on `/api/v1/me`; that read does not use it for authorization. Caddy supplies the address directly to the API for sign-in rate limiting. A future server-side call that needs the client address must use only a proxy-established value from a verified trust path, not a browser-supplied header.

See the [Rendering Strategy Table](../../docs/architecture/frontend-rendering-strategy.md) for current routes.

## Dependencies and licences

| Dependency                                                                                            | Version                 | Licence    |
| ----------------------------------------------------------------------------------------------------- | ----------------------- | ---------- |
| [Next.js](https://github.com/vercel/next.js/tree/v16.4.6), including its ESLint config                | 16.4.6                  | MIT        |
| [React and React DOM](https://github.com/react/react/tree/v19.3.1)                                    | 19.3.1                  | MIT        |
| [Tailwind CSS and its PostCSS plugin](https://github.com/tailwindlabs/tailwindcss/tree/v4.3.5)        | 4.3.5                   | MIT        |
| [PostCSS](https://github.com/postcss/postcss/tree/8.5.34)                                             | 8.5.34                  | MIT        |
| [TypeScript](https://github.com/microsoft/TypeScript/tree/v5.9.3)                                     | 5.9.3                   | Apache-2.0 |
| [DefinitelyTyped](https://github.com/DefinitelyTyped/DefinitelyTyped) Node, React and React DOM types | 26.6.11, 19.3.3, 19.3.0 | MIT        |
| [ESLint](https://github.com/eslint/eslint/tree/v9.39.5)                                               | 9.39.5                  | MIT        |
| [Prettier](https://github.com/prettier/prettier/tree/3.10.1)                                          | 3.10.1                  | MIT        |
| [shadcn `cn`](https://github.com/shadcn-ui/cn)                                                        | 0.5.2                   | MIT        |

The shadcn/ui Input is adapted source; see [third-party notices](THIRD-PARTY-NOTICES.txt).

The lockfile also includes browser-compatibility data from Can I use (`caniuse-lite`, CC BY 4.0). Confirm ARC-10 treatment of data-only transitive licences before publishing an image that redistributes the data.
