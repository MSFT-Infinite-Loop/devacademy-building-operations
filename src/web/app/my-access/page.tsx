import type { Metadata } from "next";
import { redirect } from "next/navigation";
import type { RoleKind, ScopeKind } from "@/lib/auth-contract";
import { loadMyAccess } from "@/lib/my-access";
import { SignOutButton } from "./sign-out-button";

export const metadata: Metadata = {
  title: "My access",
};

const roleLabels: Record<RoleKind, string> = {
  Administrator: "Administrator",
  BuildingManager: "Building Manager",
  Resident: "Resident",
  Technician: "Technician",
};

const scopeLabels: Record<ScopeKind, string> = {
  Platform: "Platform",
  Building: "Building",
  Unit: "Unit",
  Derived: "Current relationships",
};

export default async function MyAccessPage() {
  const result = await loadMyAccess();
  if (result.state === "signed-out") redirect("/sign-in");

  return (
    <main className="mx-auto w-full max-w-2xl space-y-4 px-4 py-8 sm:px-6">
      <section
        aria-labelledby="access-title"
        className="space-y-5 rounded-lg border border-border bg-card p-6 shadow-sm"
      >
        <h1 id="access-title" className="text-2xl font-semibold">
          My access
        </h1>
        {result.state === "ready" ? (
          <>
            <p>Signed in as {result.access.displayName}.</p>
            <div className="space-y-2">
              <h2 className="text-lg font-semibold">Roles and scope</h2>
              {result.access.roles.length === 0 ? (
                <p>No roles or access are currently assigned.</p>
              ) : (
                <ul className="divide-y divide-border rounded-md border border-border">
                  {result.access.roles.map(({ role, scope }) => (
                    <li
                      key={`${role}:${scope.type}:${scope.id ?? ""}`}
                      className="px-4 py-3"
                    >
                      <p className="font-medium">{roleLabels[role]}</p>
                      <p className="text-sm text-muted-foreground">
                        {scopeLabels[scope.type]}
                        {scope.name ? `: ${scope.name}` : ""}
                      </p>
                    </li>
                  ))}
                </ul>
              )}
            </div>
          </>
        ) : result.state === "forbidden" ? (
          <p role="alert">You do not have permission to view this page.</p>
        ) : (
          <div className="space-y-2">
            <p role="alert">We could not load your access right now.</p>
            <a href="/my-access" className="text-primary underline">
              Try again
            </a>
          </div>
        )}
        <SignOutButton />
      </section>
    </main>
  );
}
