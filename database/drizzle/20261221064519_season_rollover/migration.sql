ALTER TABLE "season" ADD COLUMN "archive" jsonb;--> statement-breakpoint
ALTER TABLE "user" ADD COLUMN "archivedAt" timestamp with time zone;