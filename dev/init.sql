-- The roles Supabase has that our migrations and API expect. Runs once, when the local database is created.
create role anon;
create role authenticated;
create role supabase_auth_admin;
create role service_role bypassrls;
grant usage on schema public to service_role;
alter default privileges in schema public grant all on tables to service_role;
alter default privileges in schema public grant all on sequences to service_role;
