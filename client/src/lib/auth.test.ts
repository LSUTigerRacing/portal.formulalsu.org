import { expect, test } from "bun:test";

import { cookieDomain, safeNext } from "./auth.ts";

const portal = "https://portal.formulalsu.org";
const apps = ["https://slop.formulalsu.org", "https://portal.formulalsu.org"];
const next = (value: string | null): string | undefined => safeNext(value, portal, apps)?.href;

test("safeNext allows the portal and registered apps", () => {
    expect(next("/projects?id=4")).toBe("https://portal.formulalsu.org/projects?id=4");
    expect(next("https://slop.formulalsu.org/leads/7")).toBe("https://slop.formulalsu.org/leads/7");
});

test("safeNext refuses everything else", () => {
    for (const bad of [
        null,
        "",
        "https://evil.example",
        "//evil.example/x",
        "/\\evil.example",
        "https://slop.formulalsu.org.evil.example/",
        "https://slop.formulalsu.org@evil.example/",
        "http://slop.formulalsu.org/",
        "javascript:alert(1)"
    ]) {
        expect(next(bad)).toBeUndefined();
    }
});

test("cookieDomain shares the cookie only under formulalsu.org", () => {
    expect(cookieDomain("portal.formulalsu.org")).toBe(".formulalsu.org");
    expect(cookieDomain("formulalsu.org")).toBe(".formulalsu.org");
    expect(cookieDomain("127.0.0.1")).toBeUndefined();
    expect(cookieDomain("evilformulalsu.org")).toBeUndefined();
});
