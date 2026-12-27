import { dev } from "$app/environment";
import { safeNext } from "$lib/auth";
import { fail, redirect } from "@sveltejs/kit";

import type { Actions, PageServerLoad } from "./$types.js";

/** Public page: send it as HTML, so it shows (and signs people in) before any JavaScript loads. */
export const ssr = true;

export const load = (async ({ locals, url }) => {
    const next = url.searchParams.get("next");

    if (locals.member?.access.portal) {
        const target = safeNext(next, url.origin);
        redirect(303, target && target.pathname !== "/login" ? target : "/dashboard");
    }

    return {
        next,
        /** Signed in, but this account has no portal access. */
        signedInAs: locals.member?.email ?? null,
        failed: url.searchParams.has("failed"),
        canSkip: dev && !locals.supabase
    };
}) satisfies PageServerLoad;

export const actions = {
    /** Starts the Google round trip. Google sends people back to /auth/callback. */
    google: async ({ locals, request, url }) => {
        if (!locals.supabase) return fail(503, { message: "Sign-in isn't configured." });

        const next = (await request.formData()).get("next");
        const callback = new URL("/auth/callback", url.origin);
        if (typeof next === "string" && next) callback.searchParams.set("next", next);

        const { data, error } = await locals.supabase.auth.signInWithOAuth({
            provider: "google",
            options: { redirectTo: callback.href }
        });
        if (error) return fail(502, { message: "Couldn't reach Google. Try again in a moment." });
        redirect(303, data.url);
    }
} satisfies Actions;
