"use client";

import { useActionState } from "react";
import { submitAuth, type AuthFailure } from "@/lib/auth-browser";

export function SignOutButton() {
  const [failure, submit, pending] = useActionState<AuthFailure | null>(
    async () => {
      const result = await submitAuth({ kind: "sign-out" });
      if (!result.ok) return result;

      window.location.replace("/sign-in");
      return null;
    },
    null,
  );

  return (
    <form action={submit} className="space-y-2" aria-busy={pending}>
      {failure && (
        <p role="alert" className="rounded-md border border-border p-3 text-sm">
          {failure.message}
        </p>
      )}
      <button
        type="submit"
        disabled={pending}
        className="min-h-11 rounded-md border border-input px-4 text-sm font-semibold focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring disabled:cursor-not-allowed disabled:opacity-60"
      >
        {pending ? "Signing out..." : "Sign out"}
      </button>
      <p className="sr-only" role="status">
        {pending ? "Signing out..." : ""}
      </p>
    </form>
  );
}
