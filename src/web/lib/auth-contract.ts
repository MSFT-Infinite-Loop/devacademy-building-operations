const roleKinds = [
  "Administrator",
  "BuildingManager",
  "Resident",
  "Technician",
] as const;
const scopeKinds = ["Platform", "Building", "Unit", "Derived"] as const;

export type RoleKind = (typeof roleKinds)[number];
export type ScopeKind = (typeof scopeKinds)[number];

type RoleScope = {
  role: RoleKind;
  scope: { type: ScopeKind; id: string | null; name: string | null };
};

export type MyAccess = {
  personId: string;
  displayName: string;
  roles: RoleScope[];
};

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function isRoleScope(value: unknown): value is RoleScope {
  if (!isObject(value) || !isObject(value.scope)) {
    return false;
  }

  const { role, scope } = value;
  return (
    roleKinds.some((kind) => kind === role) &&
    scopeKinds.some((kind) => kind === scope.type) &&
    (scope.id === null || typeof scope.id === "string") &&
    (scope.name === null || typeof scope.name === "string")
  );
}

export function isMyAccess(value: unknown): value is MyAccess {
  return (
    isObject(value) &&
    typeof value.personId === "string" &&
    typeof value.displayName === "string" &&
    Array.isArray(value.roles) &&
    value.roles.every(isRoleScope)
  );
}
