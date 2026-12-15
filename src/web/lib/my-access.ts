import "server-only";
import { cookies } from "next/headers";
import { isMyAccess, type MyAccess } from "./auth-contract";

type AccessResult =
  | { state: "signed-out" | "forbidden" | "unavailable" }
  | { state: "ready"; access: MyAccess };

function apiOrigin(): string | null {
  const value =
    process.env.API_INTERNAL_ORIGIN ??
    (process.env.NODE_ENV === "development" ? "http://127.0.0.1:5080" : "");
  if (!URL.canParse(value)) return null;

  const url = new URL(value);
  const isLoopback = ["127.0.0.1", "localhost", "[::1]"].includes(url.hostname);
  if (
    (url.protocol !== "https:" && !(url.protocol === "http:" && isLoopback)) ||
    url.username ||
    url.password ||
    url.pathname !== "/" ||
    url.search ||
    url.hash
  ) {
    return null;
  }

  return url.origin;
}

function unavailable(reason: string): AccessResult {
  console.error(`My access: ${reason}`);
  return { state: "unavailable" };
}

export async function loadMyAccess(): Promise<AccessResult> {
  const session = (await cookies()).get("__Host-session");
  if (!session) return { state: "signed-out" };

  const origin = apiOrigin();
  if (!origin) return unavailable("API_INTERNAL_ORIGIN is missing or invalid.");

  try {
    const response = await fetch(new URL("/api/v1/me", origin), {
      headers: {
        Cookie: `__Host-session=${encodeURIComponent(session.value)}`,
      },
      cache: "no-store",
      redirect: "error",
      signal: AbortSignal.timeout(10_000),
    });
    if (response.status === 401) return { state: "signed-out" };
    if (response.status === 403) return { state: "forbidden" };
    if (response.status !== 200) {
      return unavailable(`The API returned HTTP ${response.status}.`);
    }

    const access: unknown = await response.json();
    if (!isMyAccess(access)) {
      return unavailable("The API returned an unexpected response.");
    }
    return { state: "ready", access };
  } catch (error) {
    if (
      error instanceof TypeError ||
      error instanceof SyntaxError ||
      (error instanceof DOMException && error.name === "TimeoutError")
    ) {
      return unavailable("The API request could not be completed.");
    }
    throw error;
  }
}
