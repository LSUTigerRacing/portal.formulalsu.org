CREATE TABLE "season" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
	"name" text NOT NULL,
	"competitionName" text NOT NULL,
	"competitionDate" date NOT NULL,
	"phases" jsonb DEFAULT '[]' NOT NULL,
	"milestones" jsonb DEFAULT '[]' NOT NULL,
	"createdAt" timestamp with time zone DEFAULT now() NOT NULL,
	"updatedAt" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
ALTER TABLE "season" ENABLE ROW LEVEL SECURITY;