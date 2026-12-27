import type { ImportMember } from "$lib/modules/API";

/** Splits CSV text into rows of cells. Quoted cells may hold commas, line breaks, and doubled quotes, as Google Forms answers do. */
export function parseCsv(text: string): string[][] {
    const rows: string[][] = [[]];
    let cell = "";
    let quoted = false;
    const source = text.replace(/^\uFEFF/, "");
    for (let i = 0; i < source.length; i++) {
        const char = source[i]!;
        if (quoted) {
            if (char !== '"') cell += char;
            else if (source[i + 1] === '"') cell += source[++i];
            else quoted = false;
        } else if (char === '"') quoted = true;
        else if (char === "," || char === "\n") {
            rows.at(-1)!.push(cell.trim());
            cell = "";
            if (char === "\n") rows.push([]);
        } else cell += char;
    }
    rows.at(-1)!.push(cell.trim());
    return rows.filter(row => row.some(Boolean));
}

/** Which column of the file holds each detail. -1 when none does. `lastName` is only for forms that ask for it separately. */
export type Columns = Record<"name" | "lastName" | "email" | "sid" | "gradYear", number>;

/** A first guess from the form's questions, which the admin can correct. */
export function guessColumns(headers: string[]): Columns {
    const find = (match: RegExp, not = /^$/): number => headers.findIndex(h => match.test(h) && !not.test(h));
    const lastName = find(/last name|surname/i, /first/i);
    return {
        name: lastName >= 0 ? find(/first name/i) : find(/name/i),
        lastName,
        email: find(/e-?mail/i),
        sid: find(/\b89|student id|lsu ?id/i, /e-?mail/i),
        gradYear: find(/grad/i)
    };
}

export interface ImportRow extends ImportMember {
    /** Why this row is left out, or undefined when it's ready to add. */
    skip?: string;
}

/**
 * Turns the file's rows into people. The rules match "Add member" and the API's `ImportMemberDto`; change them together.
 * `members` holds the emails already on the roster, lowercase.
 */
export function toImportRows(rows: string[][], columns: Columns, members: ReadonlySet<string>): ImportRow[] {
    const cell = (row: string[], column: number): string => row[column] ?? "";
    const people = rows.map(row => ({
        name: [cell(row, columns.name), cell(row, columns.lastName)].filter(Boolean).join(" "),
        email: cell(row, columns.email).toLowerCase(),
        sid: Number(cell(row, columns.sid).replace(/\D/g, "")),
        // Answers like "May 2028" are fine.
        gradYear: Number(/\b20\d\d\b/.exec(cell(row, columns.gradYear))?.[0] ?? 0)
    }));
    // Google Forms lists answers oldest first, so someone who signed up twice corrected themselves in the later one.
    const latest = new Map(people.map((person, i) => [person.email, i]));

    return people.map((person, i) => {
        const skip = !person.name
            ? "No name"
            : !/^[^\s@]+@lsu\.edu$/.test(person.email)
              ? "Not an @lsu.edu email"
              : members.has(person.email)
                ? "Already a member"
                : latest.get(person.email) !== i
                  ? "Signed up again later in the file"
                  : !/^89\d{7}$/.test(String(person.sid))
                    ? "89 number isn't 9 digits starting with 89"
                    : person.gradYear < 2020 || person.gradYear > 2040
                      ? "No graduation year"
                      : undefined;
        return { ...person, skip };
    });
}
