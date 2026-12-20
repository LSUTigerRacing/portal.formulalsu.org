ALTER TABLE "project" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
ALTER TABLE "project_column" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
ALTER TABLE "project_task" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
ALTER TABLE "project_task_user" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
ALTER TABLE "project_user" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
ALTER TABLE "order" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
ALTER TABLE "order_item" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
ALTER TABLE "order_review" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
ALTER TABLE "user" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
ALTER TABLE "order_item" ALTER COLUMN "price" SET DATA TYPE numeric(10,2) USING "price"::numeric(10,2);--> statement-breakpoint
CREATE INDEX "project_authorId_index" ON "project" ("authorId");--> statement-breakpoint
CREATE INDEX "project_column_projectId_index" ON "project_column" ("projectId");--> statement-breakpoint
CREATE INDEX "project_task_projectId_index" ON "project_task" ("projectId");--> statement-breakpoint
CREATE INDEX "project_task_columnId_index" ON "project_task" ("columnId");--> statement-breakpoint
CREATE INDEX "project_task_authorId_index" ON "project_task" ("authorId");--> statement-breakpoint
CREATE INDEX "project_task_user_userId_index" ON "project_task_user" ("userId");--> statement-breakpoint
CREATE INDEX "project_user_userId_index" ON "project_user" ("userId");--> statement-breakpoint
CREATE INDEX "order_requesterId_index" ON "order" ("requesterId");--> statement-breakpoint
CREATE INDEX "order_item_orderId_index" ON "order_item" ("orderId");--> statement-breakpoint
CREATE INDEX "order_review_orderId_index" ON "order_review" ("orderId");--> statement-breakpoint
ALTER TABLE "project" ADD CONSTRAINT "project_deadline_after_start" CHECK ("deadline" >= "startDate");--> statement-breakpoint
ALTER TABLE "order_item" ADD CONSTRAINT "order_item_quantity_positive" CHECK ("quantity" > 0);--> statement-breakpoint
ALTER TABLE "order_item" ADD CONSTRAINT "order_item_price_nonnegative" CHECK ("price" >= 0);