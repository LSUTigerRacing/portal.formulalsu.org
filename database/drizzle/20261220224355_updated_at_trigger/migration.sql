-- Keeps "updatedAt" current on every update, whoever writes the row. Drizzle's $onUpdate only runs
-- for writes made through Drizzle, and the API writes through Supabase's REST API.
CREATE FUNCTION public.set_updated_at() RETURNS trigger LANGUAGE plpgsql SET search_path = '' AS $$
BEGIN
  NEW."updatedAt" := now();
  RETURN NEW;
END;
$$;--> statement-breakpoint
CREATE TRIGGER set_updated_at BEFORE UPDATE ON "user" FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();--> statement-breakpoint
CREATE TRIGGER set_updated_at BEFORE UPDATE ON "project" FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();--> statement-breakpoint
CREATE TRIGGER set_updated_at BEFORE UPDATE ON "project_task" FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();--> statement-breakpoint
CREATE TRIGGER set_updated_at BEFORE UPDATE ON "order" FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();
