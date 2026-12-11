# Building Operations web scaffold

This scaffold supports the walking skeleton ([#12](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/12)). It follows the direction in the [frontend ADR](../../docs/adr/ADR-Frontend-Framework.md) without changing that ADR's status. `/sign-in` shows a disabled layout: the app cannot collect credentials, call auth endpoints, or start a session. The protected **My access** route is not implemented.

## Run locally

Use Node.js 26 LTS and npm. From this directory:

```text
npm ci
npm run dev
```

Open <http://127.0.0.1:3000/sign-in>. The loopback HTTP server is for standalone layout development only, not for cookie or sign-in testing.

```text
npm run format:check
npm run lint
npm run typecheck
npm run build
npm start
```

`npm start` serves the production build. The formatting, lint, type and build scripts are available for CI integration; this scaffold does not configure CI.

## Integration boundary

The [pinned OpenAPI](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/blob/5fcf33d6b7fe1ab420359557f44fd3630f17856a/src/api/InfiniteLoop.Api/openapi/v1.json) exposes `GET /api/v1/system/info`, not sign-in, sign-out, or `/me`. Once the identity contract is published, types should come from the committed OpenAPI document. The [walking-skeleton spec](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/pull/34) and its review threads describe the proposed browser-to-API antiforgery flow and local HTTPS routing. This scaffold adds no Next.js API relay or mock session.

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
