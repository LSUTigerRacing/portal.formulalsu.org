import type { TRAPI } from "@/common/typings/api.ts";

/** What a member must have on file to be in good standing. Shown on Profile, counted on Home. */
export const membershipChecklist = (user: TRAPI.User): Array<{ label: string; done: boolean; todo: string }> => [
    { label: "Membership fee", done: user.feeStatus, todo: "Not paid yet. Pay your dues through the finance team." },
    {
        label: "Hazing prevention certificate",
        done: user.hazingStatus,
        todo: "Not submitted. Send your certificate to club administration."
    },
    { label: "Shirt size", done: Boolean(user.shirtSize), todo: "Not set. Add it so we can order your team shirt." }
];
