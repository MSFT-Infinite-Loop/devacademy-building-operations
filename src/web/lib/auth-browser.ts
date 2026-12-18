type AuthAttempt =
  { kind: "sign-in"; email: string; password: string } | { kind: "sign-out" };

export type AuthFailure = {
  ok: false;
  message: string;
  fields?: Partial<Record<"email" | "password", string>>;
};

type AuthResult = { ok: true } | AuthFailure;

function fail(message: string): AuthFailure {
  return { ok: false, message };
}

function antiforgeryFailure(): AuthFailure {
  return fail("The security check did not pass. Please try again.");
}

function readAntiforgeryToken(): string | null {
  const cookie = document.cookie
    .split(";")
    .map((part) => part.trim())
    .find((part) => part.startsWith("XSRF-TOKEN="));
  if (!cookie) return null;

  try {
    const token = decodeURIComponent(cookie.slice("XSRF-TOKEN=".length));
    return /^[A-Za-z0-9_-]+$/.test(token) ? token : null;
  } catch (error) {
    if (error instanceof URIError) return null;
    throw error;
  }
}

function isUnavailable(error: unknown): boolean {
  return (
    error instanceof TypeError ||
    (error instanceof DOMException && error.name === "TimeoutError")
  );
}

async function request(
  path: string,
  init?: RequestInit,
): Promise<Response | null> {
  try {
    return await fetch(path, {
      ...init,
      cache: "no-store",
      credentials: "same-origin",
      mode: "same-origin",
      redirect: "error",
      signal: AbortSignal.timeout(10_000),
    });
  } catch (error) {
    if (isUnavailable(error)) return null;
    throw error;
  }
}

async function describeFailure(
  response: Response | null,
  kind: AuthAttempt["kind"],
): Promise<AuthFailure> {
  if (response?.status === 401 && kind === "sign-in") {
    return fail("Could not sign in with those credentials.");
  }

  if (response?.status === 429) {
    const retryAfter = response.headers.get("Retry-After");
    const seconds = retryAfter === null ? NaN : Number(retryAfter);
    return fail(
      Number.isSafeInteger(seconds) && seconds > 0
        ? `Too many sign-in attempts. Try again in ${seconds} seconds.`
        : "Too many sign-in attempts. Wait a moment and try again.",
    );
  }

  if (response?.status === 400) {
    let problem: unknown;
    try {
      problem = await response.json();
    } catch (error) {
      if (!(error instanceof SyntaxError) && !isUnavailable(error)) throw error;
    }

    if (typeof problem === "object" && problem !== null) {
      if ("type" in problem && problem.type === "antiforgery-invalid") {
        return antiforgeryFailure();
      }

      if ("type" in problem && problem.type === "https-required") {
        return fail("Open the app through its HTTPS address and try again.");
      }

      if (
        kind === "sign-in" &&
        "errors" in problem &&
        typeof problem.errors === "object" &&
        problem.errors !== null
      ) {
        const fields: NonNullable<AuthFailure["fields"]> = {};
        for (const key of Object.keys(problem.errors)) {
          switch (key.split(".").pop()?.toLowerCase()) {
            case "email":
              fields.email = "Enter a valid email address.";
              break;
            case "password":
              fields.password = "Check your password and try again.";
              break;
          }
        }
        return {
          ok: false,
          message: "Check your sign-in details and try again.",
          fields,
        };
      }
    }
  }

  return fail(
    kind === "sign-in"
      ? "Sign-in is unavailable. Try again."
      : "Could not confirm sign-out. Try again.",
  );
}

export async function submitAuth(attempt: AuthAttempt): Promise<AuthResult> {
  const tokenResponse = await request("/api/v1/auth/antiforgery");
  if (tokenResponse?.status !== 204) {
    return describeFailure(tokenResponse, attempt.kind);
  }

  const token = readAntiforgeryToken();
  if (!token) return antiforgeryFailure();

  const headers = new Headers({ "X-XSRF-TOKEN": token });
  let body: string | undefined;
  if (attempt.kind === "sign-in") {
    headers.set("Content-Type", "application/json");
    body = JSON.stringify({ email: attempt.email, password: attempt.password });
  }

  const response = await request(`/api/v1/auth/${attempt.kind}`, {
    method: "POST",
    headers,
    body,
  });
  if (
    response?.status === 204 ||
    (attempt.kind === "sign-out" && response?.status === 401)
  ) {
    return { ok: true };
  }

  return describeFailure(response, attempt.kind);
}
