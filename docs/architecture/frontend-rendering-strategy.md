# Frontend rendering strategy

**Requirements:** FE-C02, FE-C03. **Scope:** walking-skeleton frontend for [#59](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/59).

| Route           | Who       | Rendering                                           | Data freshness                 | Why                                                                        |
| --------------- | --------- | --------------------------------------------------- | ------------------------------ | -------------------------------------------------------------------------- |
| `/`             | Everyone  | Static App Router redirect                          | No application data            | Route visitors to `/sign-in` without a fetch or client guard.              |
| `/sign-in`      | Everyone  | Prerendered shell with a client form                | Fresh token on each attempt    | Render a public page; the browser submits directly to the same-origin API. |
| `/my-access`    | Signed in | Personalized SSR, with a client button for sign-out | Per-request API read; no store | Render the real user's roles and scope and redirect signed-out visitors.   |
| Unmatched paths | Everyone  | Framework-provided static 404                       | No application data            | Report missing routes without loading product data.                        |

The sign-out component performs a direct browser-to-API write. Only the server component forwards the session cookie for `/api/v1/me`; no session or access data enters a shared cache. The interactive map and other routes are outside this walking-skeleton slice.
