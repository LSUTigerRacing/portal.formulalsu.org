ALTER TABLE "user" ADD COLUMN "lastSeenAt" timestamp with time zone;--> statement-breakpoint
ALTER TABLE "user" ADD COLUMN "lastContributedAt" timestamp with time zone;--> statement-breakpoint
ALTER TABLE "user" ADD COLUMN "keptAt" timestamp with time zone;--> statement-breakpoint
ALTER TABLE "user" ALTER COLUMN "system" DROP NOT NULL;--> statement-breakpoint
ALTER TABLE "user" ALTER COLUMN "subsystem" DROP NOT NULL;