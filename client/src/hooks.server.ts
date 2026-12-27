import { dev } from "$app/environment";
import { env } from "$env/dynamic/public";
import { cookieDomain, toMember } from "$lib/auth";
import { createServerClient } from "@supabase/ssr";
import { error, type Handle, type ResolveOptions } from "@sveltejs/kit";

// Preload the fonts too, so text doesn't wait for the stylesheet before its font starts downloading.
const preload: ResolveOptions["preload"] = ({ type }) => type !== "asset";

/**
 * Runs on every request to the portal's server. It reads the shared sign-in cookie, refreshes it when it's
 * about to expire, and puts the signed-in person (or null) on `locals` for loads and actions to check.
 */
export const handle: Handle = async ({ event, resolve }) => {
    if (!env.PUBLIC_SUPABASE_URL || !env.PUBLIC_SUPABASE_PUBLISHABLE_KEY) {
        // Local development without Supabase: everyone is signed out and pages show sample data.
        if (!dev) error(500, "Sign-in isn't configured.");
        event.locals.supabase = null;
        event.locals.member = null;
        return await resolve(event, { preload });
    }

    event.locals.supabase = createServerClient(env.PUBLIC_SUPABASE_URL, env.PUBLIC_SUPABASE_PUBLISHABLE_KEY, {
        cookieOptions: { domain: cookieDomain(event.url.hostname) },
        cookies: {
            getAll: () => event.cookies.getAll(),
            setAll: cookies => {
                for (const { name, value, options } of cookies) {
                    // Dev runs on plain http, where Safari drops Secure cookies and sign-in never finishes.
                    event.cookies.set(name, value, { ...options, path: "/", secure: !dev });
                }
            }
        }
    });

    // getClaims() checks the token's signature (locally, with asymmetric signing keys) and refreshes it if expired.
    const { data } = await event.locals.supabase.auth.getClaims();
    event.locals.member = data ? toMember(data.claims) : null;

    return await resolve(event, { preload });
};
