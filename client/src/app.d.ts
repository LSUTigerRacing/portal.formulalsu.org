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
        // interface PageState {}
        // interface Platform {}
    }
}

export {};
