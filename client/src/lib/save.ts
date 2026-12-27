import { isAxiosError } from "axios";
import { toast } from "svelte-sonner";

export type SaveArgs = [remote: () => Promise<unknown>, local: () => void, done: string, detail?: () => string];

/** The API's own words when it refuses a change ("There has to be at least one Superadmin…"), which it sends as plain text. */
function refusal(err: unknown): string | undefined {
    if (!isAxiosError(err) || !err.response) return undefined;
    const { status, data, headers } = err.response;
    const plain = String(headers["content-type"]).startsWith("text/plain");
    return status >= 400 && status < 500 && plain && typeof data === "string" && data ? data : undefined;
}

/**
 * Save a change from a page: send it to the API, then show it on the page and confirm with a toast.
 * With sample data there's no API to save to, so it's only shown. Returns whether it saved, so a form can stay
 * open (and keep what was typed) when it didn't.
 */
export async function saveChange(sample: boolean, ...[remote, local, done, detail]: SaveArgs): Promise<boolean> {
    if (sample) {
        local();
        toast.success(done, {
            description: [detail?.(), "Sample data: this change isn't saved."].filter(Boolean).join(" ")
        });
        return true;
    }
    try {
        await remote();
        local();
        toast.success(done, { description: detail?.() });
        return true;
    } catch (err) {
        toast.error(refusal(err) ?? "That didn't save. Check your connection and try again.");
        return false;
    }
}
