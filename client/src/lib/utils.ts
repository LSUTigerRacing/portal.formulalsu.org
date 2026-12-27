import { clsx, type ClassValue } from "clsx";
import { twMerge } from "tailwind-merge";

export function cn(...inputs: ClassValue[]): string {
    return twMerge(clsx(inputs));
}

export type WithoutChild<T> = T extends { child?: any } ? Omit<T, "child"> : T;

export type WithoutChildren<T> = T extends { children?: any } ? Omit<T, "children"> : T;
export type WithoutChildrenOrChild<T> = WithoutChildren<WithoutChild<T>>;
export type WithElementRef<T, U extends HTMLElement = HTMLElement> = T & { ref?: U | null };

export type Unpacked<T> = T extends (infer U)[] ? U : T;

/** "Avery Thibodeaux" -> "AT". */
export const initials = (name: string): string =>
    name
        .split(" ")
        .map(part => part[0])
        .join("")
        .slice(0, 2)
        .toUpperCase();

const dateFormat = new Intl.DateTimeFormat("en-US", { month: "short", day: "numeric" });
const moneyFormat = new Intl.NumberFormat("en-US", { style: "currency", currency: "USD" });

/**
 * "2026-12-19" -> "Dec 19". For calendar days (deadlines, phases): the API sends some as midnight UTC, which is
 * the evening before in Louisiana, so the time part is dropped.
 */
export const formatDate = (iso: string): string => dateFormat.format(new Date(`${iso.slice(0, 10)}T00:00:00`));

const dayFormat = new Intl.DateTimeFormat("en-US", { month: "short", day: "numeric", year: "numeric" });

/** When something last happened ("Sep 12, 2026", in the reader's time zone), or "Never". */
export const lastDate = (iso: string | null): string => (iso ? dayFormat.format(new Date(iso)) : "Never");

export const formatMoney = (amount: number): string => moneyFormat.format(amount);

/** Whole days from today until `iso` (negative when past). */
export const daysUntil = (iso: string): number => {
    const start = new Date();
    start.setHours(0, 0, 0, 0);
    return Math.round((new Date(`${iso.slice(0, 10)}T00:00:00`).getTime() - start.getTime()) / 86_400_000);
};
