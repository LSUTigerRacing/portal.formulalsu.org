import { sql } from "drizzle-orm";
import { check, index, pgTable, primaryKey } from "drizzle-orm/pg-core";

import { orderStatus, subsystems } from "./_enums.ts";
import { User } from "./User.ts";

import { OrderStatus } from "@/common/config/enums.ts";

export const Order = pgTable.withRLS(
    "order",
    t => ({
        id: t.uuid().primaryKey().defaultRandom(),
        requesterId: t
            .uuid()
            .notNull()
            .references(() => User.id),

        name: t.text().notNull(),
        subsystem: subsystems().notNull(),
        status: orderStatus().notNull().default(OrderStatus.Pending),
        deadline: t.timestamp({ withTimezone: true }).notNull(),
        notes: t.text(),

        createdAt: t.timestamp({ withTimezone: true }).notNull().defaultNow(),
        updatedAt: t.timestamp({ withTimezone: true }).notNull().defaultNow()
    }),
    t => [index().on(t.requesterId)]
);

export const OrderItem = pgTable.withRLS(
    "order_item",
    t => ({
        id: t.uuid().primaryKey().defaultRandom(),
        orderId: t
            .uuid()
            .notNull()
            .references(() => Order.id, { onDelete: "cascade" }),

        name: t.text().notNull(),
        partNumber: t.text().notNull(),
        supplier: t.text().notNull(),
        url: t.text().notNull(),
        quantity: t.integer().notNull(),
        price: t.numeric({ precision: 10, scale: 2 }).notNull()
    }),
    t => [
        index().on(t.orderId),
        check("order_item_quantity_positive", sql`${t.quantity} > 0`),
        check("order_item_price_nonnegative", sql`${t.price} >= 0`)
    ]
);

export const OrderReview = pgTable.withRLS(
    "order_review",
    t => ({
        userId: t
            .uuid()
            .notNull()
            .references(() => User.id, { onDelete: "cascade" }),
        orderId: t
            .uuid()
            .notNull()
            .references(() => Order.id, { onDelete: "cascade" }),
        value: t.boolean().notNull(),
        createdAt: t.timestamp({ withTimezone: true }).notNull().defaultNow()
    }),
    t => [primaryKey({ columns: [t.userId, t.orderId] }), index().on(t.orderId)]
);
