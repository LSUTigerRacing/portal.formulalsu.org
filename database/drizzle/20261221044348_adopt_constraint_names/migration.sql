-- Production was built with `drizzle-kit push`, possibly by drizzle-kit 0.x, which named constraints
-- `..._fk`, `<table>_<cols>_pk` and `<table>_<col>_unique`. The baseline snapshot uses 1.0 names
-- (`..._fkey`, `<table>_pkey`, `<table>_<col>_key`). Rename any old-style names so later migrations that
-- drop or change a constraint by name work. Does nothing on a database built from the baseline.
DO $$
DECLARE c record;
BEGIN
  FOR c IN
    SELECT con.conname, con.contype, cls.relname
    FROM pg_constraint con JOIN pg_class cls ON cls.oid = con.conrelid
    WHERE con.connamespace = 'public'::regnamespace
      AND ((con.contype = 'f' AND con.conname LIKE '%\_fk')
        OR (con.contype = 'p' AND con.conname LIKE '%\_pk')
        OR (con.contype = 'u' AND con.conname LIKE '%\_unique'))
  LOOP
    EXECUTE format('ALTER TABLE public.%I RENAME CONSTRAINT %I TO %I', c.relname, c.conname,
      CASE c.contype
        WHEN 'f' THEN c.conname || 'ey'
        WHEN 'p' THEN c.relname || '_pkey'
        ELSE regexp_replace(c.conname, '_unique$', '_key')
      END);
  END LOOP;
END $$;
