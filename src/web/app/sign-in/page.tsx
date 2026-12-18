import type { Metadata } from "next";
import { SignInForm } from "./sign-in-form";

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
          <p className="text-sm text-muted-foreground">
            Sign in to view your roles and access.
          </p>
        </div>
        <SignInForm />
      </section>
    </main>
  );
}
