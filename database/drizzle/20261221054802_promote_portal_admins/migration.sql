-- Portal admin rights move from the `access` table's level to the member's role (Admin or Superadmin).
-- Anyone who is a portal admin today becomes a Superadmin, so nobody loses the rights they have now.
-- Superadmins can then hand out Admin roles. The `access` level for the portal stops granting anything.
UPDATE "user" SET "role" = 'Superadmin'
WHERE lower("email") IN (SELECT "email" FROM "access" WHERE "app" = 'portal' AND "level" = 'admin')
  AND "role" <> 'Superadmin';
