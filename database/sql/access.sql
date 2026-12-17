-- Shared sign-in for TigerRacing apps: the token hook and its grants.
-- Run once in the Supabase SQL editor AFTER the `apps` and `access` tables exist (database/src/models/Access.ts).
-- Then: Dashboard -> Authentication -> Hooks -> Custom Access Token -> public.custom_access_token_hook.
-- If this function errors, nobody can sign in to anything: run the check at the bottom first.

grant select on public.access to supabase_auth_admin;

-- Stamps { "portal": "admin", "slop": "member", ... } into every token as the `access` claim.
create or replace function public.custom_access_token_hook(event jsonb)
returns jsonb language sql stable as $$
  select jsonb_set(event, '{claims,access}', coalesce(
    (select jsonb_object_agg(app, level) from public.access
      where email = lower(event->'claims'->>'email')),
    '{}'::jsonb))
$$;

grant execute on function public.custom_access_token_hook to supabase_auth_admin;
revoke execute on function public.custom_access_token_hook from anon, authenticated, public;

-- Check: should return the claims with an `access` object (empty `{}` for an unknown address).
-- select public.custom_access_token_hook('{"claims": {"email": "Someone@Gmail.com"}}');
