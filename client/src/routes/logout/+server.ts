import { redirect } from "@sveltejs/kit";

import type { RequestHandler } from "./$types.js";

/** Signs this browser out of the portal. Other devices and other team apps have their own sign-in. */
export const POST = (async ({ locals }) => {
    await locals.supabase?.auth.signOut({ scope: "local" });
    redirect(303, "/login");
}) satisfies RequestHandler;
