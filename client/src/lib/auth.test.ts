import { expect, test } from "bun:test";

import { safeNext, sessionCookie } from "./auth.ts";

const portal = "https://portal.formulalsu.org";
const next = (value: string | null): string | undefined => safeNext(value, portal)?.href;

test("safeNext allows the portal", () => {
    expect(next("/projects?id=4")).toBe("https://portal.formulalsu.org/projects?id=4");
    expect(next("https://portal.formulalsu.org/members")).toBe("https://portal.formulalsu.org/members");
});

test("safeNext refuses everything else", () => {
    for (const bad of [
        null,
        "",
        "https://evil.example",
        "//evil.example/x",
        "/\\evil.example",
        "https://slop.formulalsu.org/leads/7",
        "https://portal.formulalsu.org.evil.example/",
        "https://portal.formulalsu.org@evil.example/",
        "http://portal.formulalsu.org/",
        "javascript:alert(1)"
    ]) {
        expect(next(bad)).toBeUndefined();
    }
});

test("the sign-in cookie can't reach other formulalsu.org sites", () => {
    // Browsers accept `__Host-` only with Secure, Path=/ and no Domain.
    expect(sessionCookie(false)).toEqual({ name: "__Host-portal-auth", path: "/", secure: true });
    expect(sessionCookie(true)).toEqual({ name: "portal-auth", path: "/", secure: false });
});
