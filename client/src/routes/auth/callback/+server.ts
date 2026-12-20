import { nextUrl } from "$lib/server/supabase";
import { redirect } from "@sveltejs/kit";

import type { RequestHandler } from "./$types.js";

/** Google sends people here after sign-in. Trade the one-time code for a session cookie, then go where they were headed. */
export const GET = (async ({ locals, url }) => {
    const code = url.searchParams.get("code");
    if (!locals.supabase || !code) redirect(303, "/login?failed");

    const { error } = await locals.supabase.auth.exchangeCodeForSession(code);
    if (error) redirect(303, "/login?failed");

    redirect(303, (await nextUrl(url.searchParams.get("next"), url.origin)) ?? "/dashboard");
}) satisfies RequestHandler;
