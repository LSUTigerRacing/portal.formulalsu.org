ALTER TABLE "project" ALTER COLUMN "authorId" DROP NOT NULL;--> statement-breakpoint
ALTER TABLE "project_task" ALTER COLUMN "authorId" DROP NOT NULL;--> statement-breakpoint
ALTER TABLE "project" DROP CONSTRAINT "project_authorId_user_id_fkey", ADD CONSTRAINT "project_authorId_user_id_fkey" FOREIGN KEY ("authorId") REFERENCES "user"("id") ON DELETE SET NULL;--> statement-breakpoint
ALTER TABLE "project_task" DROP CONSTRAINT "project_task_authorId_user_id_fkey", ADD CONSTRAINT "project_task_authorId_user_id_fkey" FOREIGN KEY ("authorId") REFERENCES "user"("id") ON DELETE SET NULL;