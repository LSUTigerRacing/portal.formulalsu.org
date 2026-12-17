import { redirect } from "@sveltejs/kit";

import type { RequestHandler } from "./$types.js";

/** Signs this browser out. The cookie is shared, so that's every team app here, but not other devices. */
export const POST = (async ({ locals }) => {
    await locals.supabase?.auth.signOut({ scope: "local" });
    redirect(303, "/login");
}) satisfies RequestHandler;
