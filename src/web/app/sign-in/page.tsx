import type { Metadata } from "next";
import { Input } from "@/components/ui/input";

export const metadata: Metadata = {
  title: "Sign in",
};

export default function SignInPage() {
  return (
    <main className="mx-auto flex min-h-svh w-full max-w-md flex-col justify-center gap-4 px-4 py-8 sm:px-6">
      <p className="text-sm font-semibold text-muted-foreground">
        Building Operations Platform
      </p>
      <section
        aria-labelledby="sign-in-title"
        className="space-y-6 rounded-lg border border-border bg-card p-6 shadow-sm"
      >
        <div className="space-y-2">
          <h1 id="sign-in-title" className="text-2xl font-semibold">
            Sign in
          </h1>
          <p
            id="sign-in-availability"
            className="text-sm text-muted-foreground"
          >
            Sign-in is not connected in this scaffold.
          </p>
        </div>
        <fieldset
          aria-describedby="sign-in-availability"
          className="space-y-4"
          disabled
        >
          <legend className="sr-only">Sign-in credentials</legend>
          <div className="space-y-2">
            <label htmlFor="email" className="block text-sm font-medium">
              Email address
            </label>
            <Input id="email" type="email" autoComplete="username" />
          </div>
          <div className="space-y-2">
            <label htmlFor="password" className="block text-sm font-medium">
              Password
            </label>
            <Input
              id="password"
              type="password"
              autoComplete="current-password"
            />
          </div>
          <button
            type="button"
            className="min-h-11 w-full rounded-md bg-primary px-4 text-sm font-semibold text-primary-foreground disabled:cursor-not-allowed disabled:opacity-60"
          >
            Sign in
          </button>
        </fieldset>
      </section>
    </main>
  );
}
