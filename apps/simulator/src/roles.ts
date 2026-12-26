import type { Member, Role } from "./api";

const NAMES: Record<Role, string> = { OWNER: "dueño", ADMIN: "administrador", CASHIER: "caja", COURIER: "domiciliario" };

// After the customer, the chats go in the demo's order: the cashier, the courier and the owner.
const LANES: Role[] = ["CASHIER", "COURIER", "ADMIN", "OWNER"];

const together = new Intl.ListFormat("es", { type: "conjunction" });

// "dueño y administrador": the roles in the order the API gives them.
export function roleNames(roles: Role[]): string {
  return together.format(roles.map(role => NAMES[role]));
}

export function inLaneOrder(members: Member[]): Member[] {
  const lane = (member: Member) => Math.min(...member.roles.map(role => LANES.indexOf(role)));
  return [...members].sort((a, b) => lane(a) - lane(b));
}
