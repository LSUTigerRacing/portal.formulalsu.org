import type { JwtPayload } from "@supabase/supabase-js";

/** A signed-in person, read from their sign-in token. */
export interface Member {
    email: string;
    name: string;
    avatar?: string;
    /** App key → level, stamped into the token by the portal's token hook, e.g. `{ portal: "admin", slop: "member" }`. */
    access: Record<string, string>;
}

/**
 * The sign-in cookie, for the portal only. Browsers enforce the `__Host-` prefix: they send the cookie to this exact
 * address and nowhere else, and refuse one set by another formulalsu.org site. That needs HTTPS, which dev doesn't have.
 */
export const sessionCookie = (dev: boolean): { name: string; path: string; secure: boolean } => ({
    name: dev ? "portal-auth" : "__Host-portal-auth",
    path: "/",
    secure: !dev
});

/** A token counts only if it came from a Google sign-in. Identity is the lowercased email. */
export function toMember(claims: JwtPayload): Member | null {
    if (typeof claims.email !== "string" || !claims.email || claims.app_metadata?.provider !== "google") return null;
    const email = claims.email.toLowerCase();
    return {
        email,
        name: claims.user_metadata?.full_name ?? email.split("@")[0],
        avatar: claims.user_metadata?.avatar_url,
        access: claims.access ?? {}
    };
}

/**
 * Where to send someone after sign-in. Only pages of this portal are allowed, so `?next=` can't bounce people to an
 * outside site. Other team apps have their own sign-in: sending people back to one would loop, since it can't see ours.
 */
export function safeNext(next: string | null, portalOrigin: string): URL | null {
    if (!next) return null;
    try {
        const url = new URL(next, portalOrigin);
        return url.origin === portalOrigin ? url : null;
    } catch {
        return null;
    }
}
