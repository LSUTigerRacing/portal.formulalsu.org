-- The 2026–27 season, moved from client/src/lib/config/season.ts so leads and admins can edit it on the roadmap page.
INSERT INTO "season" ("name", "competitionName", "competitionDate", "phases", "milestones") VALUES (
  '2026–27 season', 'FSAE Michigan EV', '2027-05-12',
  '[
    {"name": "Design", "summary": "Concepts, CAD, and design reviews for every subsystem.", "start": "2026-06-01", "end": "2026-09-30"},
    {"name": "Manufacturing", "summary": "Order parts, machine, weld, and lay up the car.", "start": "2026-10-01", "end": "2027-01-31"},
    {"name": "Testing", "summary": "Shakedown, tuning, and driver practice.", "start": "2027-02-01", "end": "2027-04-30"},
    {"name": "Competition", "summary": "Static events, dynamic events, and endurance.", "start": "2027-05-01", "end": "2027-05-16"}
  ]',
  '[
    {"title": "Concept freeze", "date": "2026-07-15", "done": true},
    {"title": "Preliminary design review", "date": "2026-08-20", "done": true},
    {"title": "Critical design review", "date": "2026-09-25", "done": true},
    {"title": "Frame welded", "date": "2026-11-15", "done": true},
    {"title": "Accumulator built", "date": "2026-12-20", "done": false},
    {"title": "Rolling chassis", "date": "2027-01-25", "done": false},
    {"title": "First drive", "date": "2027-02-10", "done": false},
    {"title": "Endurance simulation", "date": "2027-03-28", "done": false},
    {"title": "Tech inspection dry run", "date": "2027-04-20", "done": false}
  ]'
);--> statement-breakpoint
CREATE TRIGGER set_updated_at BEFORE UPDATE ON "season" FOR EACH ROW EXECUTE FUNCTION public.set_updated_at();
