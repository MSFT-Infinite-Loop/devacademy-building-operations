import assert from "node:assert/strict";
import test from "node:test";
import { submitAuth } from "../lib/auth-browser.ts";
import { isMyAccess } from "../lib/auth-contract.ts";

const signIn = {
  kind: "sign-in",
  email: "resident@example.test",
  password: "synthetic-test-input",
};

function mockBrowser(t, replies) {
  const originalDocument = Object.getOwnPropertyDescriptor(
    globalThis,
    "document",
  );
  let cookies = "";
  Object.defineProperty(globalThis, "document", {
    configurable: true,
    value: {
      get cookie() {
        return cookies;
      },
    },
  });
  t.after(() => {
    if (originalDocument) {
      Object.defineProperty(globalThis, "document", originalDocument);
    } else {
      delete globalThis.document;
    }
  });
  const calls = [];
  t.mock.method(globalThis, "fetch", async (url, init) => {
    calls.push({ url, init });
    const reply = replies.shift();
    assert.ok(reply, "The browser must not issue an unplanned request");
    if (reply.token) cookies = `XSRF-TOKEN=${reply.token}`;
    return reply.response;
  });
  return calls;
}

test("sign-in and sign-out each fetch a fresh antiforgery token", async (t) => {
  const noContent = () => new Response(null, { status: 204 });
  const calls = mockBrowser(t, [
    { token: "before-sign-in", response: noContent() },
    { response: noContent() },
    { token: "signed-in-token", response: noContent() },
    { response: noContent() },
  ]);

  assert.deepEqual(await submitAuth(signIn), { ok: true });
  assert.deepEqual(await submitAuth({ kind: "sign-out" }), { ok: true });

  assert.deepEqual(
    calls.map(({ url, init }) => [url, init.method ?? "GET"]),
    [
      ["/api/v1/auth/antiforgery", "GET"],
      ["/api/v1/auth/sign-in", "POST"],
      ["/api/v1/auth/antiforgery", "GET"],
      ["/api/v1/auth/sign-out", "POST"],
    ],
  );
  assert.equal(calls[1].init.headers.get("X-XSRF-TOKEN"), "before-sign-in");
  assert.equal(calls[3].init.headers.get("X-XSRF-TOKEN"), "signed-in-token");
  assert.equal(calls[1].init.headers.get("Content-Type"), "application/json");
  assert.deepEqual(JSON.parse(calls[1].init.body), {
    email: signIn.email,
    password: signIn.password,
  });
  assert.equal(calls[3].init.body, undefined);
  assert.ok(calls.every(({ init }) => init.credentials === "same-origin"));
});

test("a missing token stops the write; a rejected token is not retried", async (t) => {
  const calls = mockBrowser(t, [
    { response: new Response(null, { status: 204 }) },
    { token: "rejected-token", response: new Response(null, { status: 204 }) },
    {
      response: Response.json(
        { type: "antiforgery-invalid", detail: "No backend details in the UI" },
        { status: 400 },
      ),
    },
  ]);

  assert.match(
    (await submitAuth(signIn)).message,
    /security check.*try again/i,
  );
  assert.equal(calls.length, 1);
  assert.match(
    (await submitAuth(signIn)).message,
    /security check.*try again/i,
  );
  assert.equal(calls.length, 3);
});

test("credential failures stay generic and validation maps to a field", async (t) => {
  const calls = mockBrowser(t, [
    { token: "token-one", response: new Response(null, { status: 204 }) },
    {
      response: Response.json(
        { detail: "An account lookup detail that must not reach the user" },
        { status: 401 },
      ),
    },
    { token: "token-two", response: new Response(null, { status: 204 }) },
    {
      response: Response.json(
        { errors: { Email: ["Backend validation text"] } },
        { status: 400 },
      ),
    },
  ]);

  assert.deepEqual(await submitAuth(signIn), {
    ok: false,
    message: "Could not sign in with those credentials.",
  });
  assert.deepEqual(await submitAuth(signIn), {
    ok: false,
    message: "Check your sign-in details and try again.",
    fields: { email: "Enter a valid email address." },
  });
  assert.equal(calls.length, 4);
});

test("My access accepts a platform role or empty access, but not a malformed scope", () => {
  const person = {
    personId: "30000000-0000-4000-8000-000000000001",
    displayName: "Synthetic person",
  };
  assert.ok(
    isMyAccess({
      ...person,
      roles: [
        {
          role: "Administrator",
          scope: { type: "Platform", id: null, name: null },
        },
      ],
    }),
  );
  assert.ok(isMyAccess({ ...person, roles: [] }));
  assert.equal(
    isMyAccess({
      ...person,
      roles: [
        { role: "Resident", scope: { type: "Unit", id: null, name: ["4B"] } },
      ],
    }),
    false,
  );
});
