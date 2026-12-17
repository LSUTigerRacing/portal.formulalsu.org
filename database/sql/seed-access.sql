-- One-time seed for shared sign-in. Fill in the addresses, then run in the Supabase SQL editor.
-- Addresses must be the Google account each person signs in with, lowercased.

insert into public.apps (key, name, url) values
  ('portal', 'Member portal', 'https://portal.formulalsu.org'),
  ('slop',   'Sponsorship outreach (SLOP)', 'https://slop.formulalsu.org');

-- The head admin. There must always be at least one portal admin; the admin screen refuses to remove the last.
insert into public.access (email, app, level, granted_by) values
  (lower('<head admin gmail>'), 'portal', 'admin', 'seed');

-- Everyone already in the portal's member list keeps portal access.
insert into public.access (email, app, level, granted_by)
  select lower(email), 'portal', 'member', 'seed' from public."user"
  on conflict do nothing;

-- One row per address in SLOP's current ALLOWED_EMAILS.
-- insert into public.access (email, app, level, granted_by) values
--   (lower('<gmail>'), 'slop', 'member', 'seed');
