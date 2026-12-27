// See https://svelte.dev/docs/kit/types#app.d.ts
// for information about these interfaces
import type { Member } from "$lib/auth";
import type { SupabaseClient } from "@supabase/supabase-js";

declare global {
    namespace App {
        // interface Error {}
        interface Locals {
            /** Null only in local development without Supabase configured. */
            supabase: SupabaseClient | null;
            member: Member | null;
        }
        // interface PageData {}
        interface PageState {
            /** Roadmap editor: the phase (by position) projects are being added to, on a page of its own. */
            addTo?: number;
        }
        // interface Platform {}
    }
}

export {};
