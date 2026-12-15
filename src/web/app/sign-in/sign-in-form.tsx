"use client";

import { useActionState, useEffect, useRef, useState } from "react";
import { Input } from "@/components/ui/input";
import { submitAuth, type AuthFailure } from "@/lib/auth-browser";

export function SignInForm() {
  const [email, setEmail] = useState("");
  const emailRef = useRef<HTMLInputElement>(null);
  const passwordRef = useRef<HTMLInputElement>(null);
  const [failure, submit, pending] = useActionState<
    AuthFailure | null,
    FormData
  >(async (_previous, formData) => {
    const emailValue = formData.get("email");
    const password = formData.get("password");
    if (typeof emailValue !== "string" || typeof password !== "string") {
      return { ok: false, message: "Enter your email address and password." };
    }

    const result = await submitAuth({
      kind: "sign-in",
      email: emailValue.trim(),
      password,
    });
    if (!result.ok) return result;

    window.location.replace("/my-access");
    return null;
  }, null);

  useEffect(() => {
    if (pending) return;
    if (failure?.fields?.email) emailRef.current?.focus();
    else if (failure?.fields?.password) passwordRef.current?.focus();
  }, [failure, pending]);

  return (
    <form action={submit} className="space-y-4" aria-busy={pending}>
      {failure && (
        <p role="alert" className="rounded-md border border-border p-3 text-sm">
          {failure.message}
        </p>
      )}
      <fieldset className="space-y-4" disabled={pending}>
        <legend className="sr-only">Sign-in credentials</legend>
        <div className="space-y-2">
          <label htmlFor="email" className="block text-sm font-medium">
            Email address
          </label>
          <Input
            ref={emailRef}
            id="email"
            name="email"
            type="email"
            autoComplete="username"
            maxLength={256}
            required
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            aria-invalid={Boolean(failure?.fields?.email)}
            aria-describedby={
              failure?.fields?.email ? "email-error" : undefined
            }
          />
          {failure?.fields?.email && (
            <p id="email-error" className="text-sm">
              {failure.fields.email}
            </p>
          )}
        </div>
        <div className="space-y-2">
          <label htmlFor="password" className="block text-sm font-medium">
            Password
          </label>
          <Input
            ref={passwordRef}
            id="password"
            name="password"
            type="password"
            autoComplete="current-password"
            maxLength={256}
            required
            aria-invalid={Boolean(failure?.fields?.password)}
            aria-describedby={
              failure?.fields?.password ? "password-error" : undefined
            }
          />
          {failure?.fields?.password && (
            <p id="password-error" className="text-sm">
              {failure.fields.password}
            </p>
          )}
        </div>
        <button
          type="submit"
          className="min-h-11 w-full rounded-md bg-primary px-4 text-sm font-semibold text-primary-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:cursor-not-allowed disabled:opacity-60"
        >
          {pending ? "Signing in..." : "Sign in"}
        </button>
      </fieldset>
      <p className="sr-only" role="status">
        {pending ? "Signing in..." : ""}
      </p>
    </form>
  );
}
