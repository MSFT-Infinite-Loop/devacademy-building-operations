# Frontend rendering strategy

**Requirements:** FE-C02, FE-C03. **Scope:** current scaffold for [#12](https://github.com/MSFT-Infinite-Loop/devacademy-building-operations/issues/12).

| Route           | Who      | Rendering                                           | Data freshness      | Why                                                                                                           |
| --------------- | -------- | --------------------------------------------------- | ------------------- | ------------------------------------------------------------------------------------------------------------- |
| `/`             | Everyone | Static App Router redirect; server component only   | No application data | Route visitors to `/sign-in` without a fetch or client guard.                                                 |
| `/sign-in`      | Everyone | Prerendered; server components only in the scaffold | No application data | Serve a fast public layout. The future interactive form will add a client boundary for direct API submission. |
| Unmatched paths | Everyone | Framework-provided static 404                       | No application data | Report missing routes without loading product data.                                                           |

**Planned, not implemented:** `/my-access` will be personalized SSR, fetching `/api/v1/me` per request and keeping the response out of shared caches. The API authorizes the request. Sign-out is a browser-to-API action. The scaffold does not yet satisfy the personalized SSR or interactive map parts of FE-C02.
