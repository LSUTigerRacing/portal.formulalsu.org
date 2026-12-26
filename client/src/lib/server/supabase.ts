import { env as privateEnv } from "$env/dynamic/private";
import { env } from "$env/dynamic/public";
import { safeNext } from "$lib/auth";
import { createClient, type SupabaseClient } from "@supabase/supabase-js";

let client: SupabaseClient | undefined;

/**
 * Server-only client with the secret key. It bypasses row-level security, so it's the only way to read or
 * change `apps` and `access`: check who's asking before every write.
 */
export function adminClient(): SupabaseClient {
    if (!env.PUBLIC_SUPABASE_URL || !privateEnv.SUPABASE_SECRET_KEY) throw new Error("Supabase isn't configured.");
    client ??= createClient(env.PUBLIC_SUPABASE_URL, privateEnv.SUPABASE_SECRET_KEY, {
        auth: { persistSession: false, autoRefreshToken: false }
    });
    return client;
}

/** Whether the member record for this email is a Superadmin. Case-insensitive, with LIKE wildcards escaped. */
export async function isSuperadmin(email: string): Promise<boolean> {
    const { data } = await adminClient()
        .from("user")
        .select("role")
        .ilike("email", email.replace(/[\\%_]/g, "\\$&"))
        .is("archivedAt", null)
        .maybeSingle();
    return data?.role === "Superadmin";
}

/** `?next=` resolved against this portal and the registered apps, or null if it points anywhere else. */
export async function nextUrl(next: string | null, portalOrigin: string): Promise<URL | null> {
    if (!next) return null;
    const { data } = await adminClient().from("apps").select("url");
    return safeNext(
        next,
        portalOrigin,
        (data ?? []).map(app => app.url as string)
    );
}
