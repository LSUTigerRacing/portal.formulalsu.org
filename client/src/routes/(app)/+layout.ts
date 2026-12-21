import { dev } from "$app/environment";
import { api } from "$lib/modules/API";
import { isAdmin } from "$lib/permissions";
import { sampleMe } from "$lib/sample";
import { error } from "@sveltejs/kit";
import { isAxiosError } from "axios";

import type { LayoutLoad } from "./$types.js";

/**
 * Runs in the browser after the server's sign-in check, so every page can read `data.me`: the signed-in
 * member's own record. In local development without an API it's the sample member.
 */
export const load = (async ({ data }) => {
    try {
        const me = (await api.fetchMe()).data;
        return { ...data, me, isAdmin: isAdmin(me), sampleMe: false };
    } catch (err) {
        if (dev) return { ...data, me: sampleMe, isAdmin: isAdmin(sampleMe), sampleMe: true };
        if (isAxiosError(err) && err.response?.status === 404) {
            error(
                404,
                "Your Google account isn't linked to a member record yet. Ask a portal admin to add you on the Members page."
            );
        }
        throw err;
    }
}) satisfies LayoutLoad;
