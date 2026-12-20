CREATE TYPE "order_status" AS ENUM('Pending', 'Denied', 'Approved', 'Delivering', 'Delivered', 'Claimed');--> statement-breakpoint
CREATE TYPE "project_priority" AS ENUM('Low', 'Medium', 'High');--> statement-breakpoint
CREATE TYPE "project_status" AS ENUM('Draft', 'Active', 'On Hold', 'Completed');--> statement-breakpoint
CREATE TYPE "project_task_priority" AS ENUM('Backlog', 'Low', 'Medium', 'High');--> statement-breakpoint
CREATE TYPE "roles" AS ENUM('Superadmin', 'Admin', 'System Lead', 'Subsystem Lead', 'Member');--> statement-breakpoint
CREATE TYPE "shirt_sizes" AS ENUM('Extra Small', 'Small', 'Medium', 'Large', 'Extra Large', 'Extra Extra Large');--> statement-breakpoint
CREATE TYPE "subsystems" AS ENUM('Frame', 'Aerodynamics', 'Ergonomics', 'Brakes', 'Suspension', 'Battery', 'Electronics', 'Low Voltage', 'Tractive System', 'App Development', 'Embedded Systems', 'Data Acquisition', 'Public Relations', 'Finance');--> statement-breakpoint
CREATE TYPE "system" AS ENUM('Chassis', 'Powertrain', 'Software', 'Business');--> statement-breakpoint
CREATE TABLE "project" (
	"id" serial PRIMARY KEY,
	"authorId" uuid NOT NULL,
	"title" text DEFAULT 'Untitled' NOT NULL,
	"description" text,
	"subsystem" "subsystems" NOT NULL,
	"priority" "project_priority" NOT NULL,
	"status" "project_status" DEFAULT 'Draft'::"project_status" NOT NULL,
	"startDate" timestamp with time zone NOT NULL,
	"deadline" timestamp with time zone NOT NULL,
	"createdAt" timestamp with time zone DEFAULT now() NOT NULL,
	"updatedAt" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
CREATE TABLE "project_column" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
	"projectId" integer NOT NULL,
	"title" text DEFAULT 'Untitled' NOT NULL,
	"color" integer DEFAULT 0 NOT NULL
);
--> statement-breakpoint
CREATE TABLE "project_task" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
	"projectId" integer NOT NULL,
	"columnId" uuid NOT NULL,
	"authorId" uuid NOT NULL,
	"title" text DEFAULT 'Untitled' NOT NULL,
	"description" text,
	"priority" "project_task_priority" DEFAULT 'Medium'::"project_task_priority" NOT NULL,
	"completed" boolean DEFAULT false NOT NULL,
	"deadline" timestamp with time zone,
	"createdAt" timestamp with time zone DEFAULT now() NOT NULL,
	"updatedAt" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
CREATE TABLE "project_task_user" (
	"taskId" uuid,
	"userId" uuid,
	CONSTRAINT "project_task_user_pkey" PRIMARY KEY("taskId","userId")
);
--> statement-breakpoint
CREATE TABLE "project_user" (
	"projectId" integer,
	"userId" uuid,
	CONSTRAINT "project_user_pkey" PRIMARY KEY("projectId","userId")
);
--> statement-breakpoint
CREATE TABLE "access" (
	"email" text,
	"app" text,
	"level" text DEFAULT 'member' NOT NULL,
	"granted_by" text NOT NULL,
	"granted_at" timestamp with time zone DEFAULT now() NOT NULL,
	CONSTRAINT "access_pkey" PRIMARY KEY("email","app"),
	CONSTRAINT "access_email_lowercase" CHECK ("email" = lower("email"))
);
--> statement-breakpoint
ALTER TABLE "access" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
CREATE TABLE "apps" (
	"key" text PRIMARY KEY,
	"name" text NOT NULL,
	"url" text NOT NULL
);
--> statement-breakpoint
ALTER TABLE "apps" ENABLE ROW LEVEL SECURITY;--> statement-breakpoint
CREATE TABLE "order" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
	"requesterId" uuid NOT NULL,
	"name" text NOT NULL,
	"subsystem" "subsystems" NOT NULL,
	"status" "order_status" DEFAULT 'Pending'::"order_status" NOT NULL,
	"deadline" timestamp with time zone NOT NULL,
	"notes" text,
	"createdAt" timestamp with time zone DEFAULT now() NOT NULL,
	"updatedAt" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
CREATE TABLE "order_item" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
	"orderId" uuid NOT NULL,
	"name" text NOT NULL,
	"partNumber" text NOT NULL,
	"supplier" text NOT NULL,
	"url" text NOT NULL,
	"quantity" integer NOT NULL,
	"price" numeric NOT NULL
);
--> statement-breakpoint
CREATE TABLE "order_review" (
	"userId" uuid,
	"orderId" uuid,
	"value" boolean NOT NULL,
	"createdAt" timestamp with time zone DEFAULT now() NOT NULL,
	CONSTRAINT "order_review_pkey" PRIMARY KEY("userId","orderId")
);
--> statement-breakpoint
CREATE TABLE "user" (
	"id" uuid PRIMARY KEY DEFAULT gen_random_uuid(),
	"name" text NOT NULL,
	"email" text NOT NULL UNIQUE,
	"role" "roles" DEFAULT 'Member'::"roles" NOT NULL,
	"sid" integer NOT NULL,
	"system" "system" NOT NULL,
	"subsystem" "subsystems" NOT NULL,
	"shirtSize" "shirt_sizes",
	"hazingStatus" boolean DEFAULT false NOT NULL,
	"feeStatus" boolean DEFAULT false NOT NULL,
	"gradYear" integer NOT NULL,
	"createdAt" timestamp with time zone DEFAULT now() NOT NULL,
	"updatedAt" timestamp with time zone DEFAULT now() NOT NULL
);
--> statement-breakpoint
ALTER TABLE "project" ADD CONSTRAINT "project_authorId_user_id_fkey" FOREIGN KEY ("authorId") REFERENCES "user"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "project_column" ADD CONSTRAINT "project_column_projectId_project_id_fkey" FOREIGN KEY ("projectId") REFERENCES "project"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "project_task" ADD CONSTRAINT "project_task_projectId_project_id_fkey" FOREIGN KEY ("projectId") REFERENCES "project"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "project_task" ADD CONSTRAINT "project_task_columnId_project_column_id_fkey" FOREIGN KEY ("columnId") REFERENCES "project_column"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "project_task" ADD CONSTRAINT "project_task_authorId_user_id_fkey" FOREIGN KEY ("authorId") REFERENCES "user"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "project_task_user" ADD CONSTRAINT "project_task_user_taskId_project_task_id_fkey" FOREIGN KEY ("taskId") REFERENCES "project_task"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "project_task_user" ADD CONSTRAINT "project_task_user_userId_user_id_fkey" FOREIGN KEY ("userId") REFERENCES "user"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "project_user" ADD CONSTRAINT "project_user_projectId_project_id_fkey" FOREIGN KEY ("projectId") REFERENCES "project"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "project_user" ADD CONSTRAINT "project_user_userId_user_id_fkey" FOREIGN KEY ("userId") REFERENCES "user"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "access" ADD CONSTRAINT "access_app_apps_key_fkey" FOREIGN KEY ("app") REFERENCES "apps"("key") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "order" ADD CONSTRAINT "order_requesterId_user_id_fkey" FOREIGN KEY ("requesterId") REFERENCES "user"("id");--> statement-breakpoint
ALTER TABLE "order_item" ADD CONSTRAINT "order_item_orderId_order_id_fkey" FOREIGN KEY ("orderId") REFERENCES "order"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "order_review" ADD CONSTRAINT "order_review_userId_user_id_fkey" FOREIGN KEY ("userId") REFERENCES "user"("id") ON DELETE CASCADE;--> statement-breakpoint
ALTER TABLE "order_review" ADD CONSTRAINT "order_review_orderId_order_id_fkey" FOREIGN KEY ("orderId") REFERENCES "order"("id") ON DELETE CASCADE;--> statement-breakpoint
CREATE POLICY "auth_hook_reads" ON "access" AS PERMISSIVE FOR SELECT TO "supabase_auth_admin" USING (true);