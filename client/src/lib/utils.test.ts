import { expect, test } from "bun:test";

import { daysUntil, formatDate } from "./utils.ts";

test("a midnight-UTC deadline shows as its own day, not the evening before", () => {
    expect(formatDate("2026-10-01T00:00:00+00:00")).toBe("Oct 1");
    expect(formatDate("2026-10-01")).toBe("Oct 1");
});

test("something due today isn't past due", () => {
    expect(daysUntil(`${new Date().toLocaleDateString("en-CA")}T00:00:00+00:00`)).toBe(0);
});
