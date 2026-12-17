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
 * Every TigerRacing app shares one sign-in cookie on `.formulalsu.org`.
 * Browsers refuse that domain anywhere else (localhost), so there the cookie stays on the current host.
 */
export const cookieDomain = (hostname: string): string | undefined =>
    hostname === "formulalsu.org" || hostname.endsWith(".formulalsu.org") ? ".formulalsu.org" : undefined;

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
 * Where to send someone after sign-in. Only this portal or a registered team app (by origin) is allowed,
 * so `?next=` can't bounce people to an outside site. Returns null for anything else.
 */
export function safeNext(next: string | null, portalOrigin: string, appUrls: string[]): URL | null {
    if (!next) return null;
    try {
        const url = new URL(next, portalOrigin);
        const allowed = [portalOrigin, ...appUrls.map(app => new URL(app).origin)];
        return allowed.includes(url.origin) ? url : null;
    } catch {
        return null;
    }
}
