import { expect, test } from "bun:test";

import { guessColumns, parseCsv, toImportRows } from "./member-import.ts";

const file = [
    '\uFEFFTimestamp,Email Address,First and last name,What is your 89 number?,Expected graduation,"Why join,\nand what interests you?"',
    '9/1/2026,Ana@lsu.edu,"Ruiz, Ana",891234567,May 2028,"I ""love"" cars,\r\nreally"',
    "9/1/2026,bo@gmail.com,Bo Li,891234568,2029,",
    "9/2/2026,cy@lsu.edu,Cy Fox,12345,2029,",
    "9/3/2026,cy@lsu.edu,Cy Fox,89-1234569,2029,",
    "9/3/2026,dee@lsu.edu,Dee Roy,891234560,2027,",
    "9/3/2026,eli@lsu.edu,Eli Orr,891234561,soon,",
    ""
].join("\r\n");

test("reads a Google Forms export", () => {
    const [headers, ...rows] = parseCsv(file);
    expect(rows).toHaveLength(6);
    expect(rows[0]!.at(-1)).toBe('I "love" cars,\r\nreally');

    const columns = guessColumns(headers!);
    expect(columns).toEqual({ name: 2, lastName: -1, email: 1, sid: 3, gradYear: 4 });

    const people = toImportRows(rows, columns, new Set(["dee@lsu.edu"]));
    expect(people[0]).toEqual({
        name: "Ruiz, Ana",
        email: "ana@lsu.edu",
        sid: 891234567,
        gradYear: 2028,
        skip: undefined
    });
    expect(people.map(p => p.skip)).toEqual([
        undefined,
        "Not an @lsu.edu email",
        "Signed up again later in the file",
        undefined,
        "Already a member",
        "No graduation year"
    ]);
});

test("joins separate first and last name questions", () => {
    const columns = guessColumns(["First Name", "Last Name", "LSU email", "Student ID", "Graduation year"]);
    expect(columns).toEqual({ name: 0, lastName: 1, email: 2, sid: 3, gradYear: 4 });
    const [person] = toImportRows([["Ana", "Ruiz", "ana@lsu.edu", "891234567", "2028"]], columns, new Set());
    expect(person).toMatchObject({ name: "Ana Ruiz", skip: undefined });
});
