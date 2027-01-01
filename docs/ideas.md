# Ideas

Loose ideas for future features, one short entry each. Nothing here is decided or approved for implementation. When work
on an idea starts, create its specification in `docs/features/` and remove the entry here.

## Adding an idea

The list is in the recommended order. Put a new idea in its place right away instead of at the end:

1. Check whether the list already contains the idea. If so, extend that entry.
2. If the purpose or scope is unclear, ask the user. If it stays open, say so in the entry.
3. Look at the existing code and the specifications in `docs/features/`, then estimate the effort roughly: small (follows
   an existing pattern), medium (a new page, new stored data or several layers) or large (a new area, or much is open).
4. Find out what the idea needs. If something is missing that is useful on its own or needed by several ideas, make it an
   entry of its own. Split an idea whose parts have different requirements.
5. Insert it after everything it needs and before everything that needs it. Within these limits, smaller ideas come first.
   Move an idea forward if waiting has a cost, for example because data has to be collected first, and give the reason.
6. Write the entry in English as `Name (effort, needs other idea): description`. Refer to other ideas by name, never by
   number, because the numbers change. Renumber the list and update the entries that need the new idea.

An idea that is too large for one change can be a group: its entry holds what applies to all steps, and the steps follow as
a nested list in their order. Each step is useful on its own and gets implemented separately. Remove a finished step, and
the whole entry with the last one.

When an idea is removed, renumber the list. Remove it from the "needs" of other entries only once it is implemented.

## List

1. Feedback (medium): colleagues report errors and wishes in the application instead of telling the user. In the
   interface it is called "Rückmeldungen", because "Meldungen" is already the message log. The user decided:
   - A simple form without an account. Every report goes to the user first. GitHub is not involved.
   - Everybody sees the list with the state (new, accepted, done or rejected) and a short answer of the user.
   - State and answer can only be changed in a browser on the computer that runs the server. The server checks this
     itself, in the API and while the interface runs on the server. No password, because the traffic is not encrypted.
   - The user can show the text of a report in large print, to take a photo of it with the Claude app, or copy it. The
     text can be shortened before, which does not change the report, and never contains the name of the colleague.
   - The menu shows the number of new reports in all browsers.
   - Done and rejected reports are deleted automatically after a period that can be set in the options, by default 2
     years after they were closed. Open ones are never deleted.
   - No screenshots for now.
   - Recurring work uses EverTask: one daily task deletes everything that has expired, later also completed jobs of job
     planning. It reads the periods on every run and deletes through the repositories, so that open browsers follow.

   Proposed, not confirmed: the form can be opened from every page; the name is optional; version, page, browser and the
   last messages are stored with the report in short form and shown to the colleague before sending; only the computer
   of the server can show the text, delete reports and change the period; reports and jobs have separate periods. In a
   container or behind a proxy that computer cannot be recognized reliably, so changes stay locked there.
2. Database care (medium): replace the yearly `VACUUM` of `TasksInit`, which is R14 of `docs/features/server-operation.md`.
   The user decided:
   - `PRAGMA optimize` runs regularly.
   - `VACUUM` runs only when more than a quarter of the file is empty, no other background work is running and the disk
     has enough free space.
   - A button also starts it, and the page shows how much space it would save.
   - The yearly date is dropped. An existing schedule in `tasks.db` must be removed as well.

   Open: how often `PRAGMA optimize` and the check for `VACUUM` run; whether the button ignores the limit of a quarter,
   although never the free space; where it is placed; and whether all of this applies to `spools.db` and `tasks.db`, as
   the yearly run does today.
3. Job planning (large, group of 6 steps): plan the jobs for applying the film, which are on paper today. The user
   decided:
   - A job has a number or name, a customer, a delivery date and an urgency, shown like the colored sleeves of the paper
     slips and as a word: white is normal, yellow is quick and red is urgent. Date and urgency apply to the
     whole job.
   - A job has one or more parts, for example a cover and an insert. Each part has its own foil, one or two laminated
     sides, sheet format, number of sheets and finishing. Parts, not jobs, are put in order and completed; a job is
     completed when all its parts are.
   - The stock stays in whole rolls. The consumption of a part is only shown, never booked.
   - The finishing is only shown. The user estimates its duration, so no date is calculated from it.

   Steps:
   1. Jobs with parts (medium to large): create, change and delete jobs and complete parts. The list has one row for each
      part, sorted by urgency and then by delivery date. Already store all data that later steps need, except the
      finishing.
      - Required: number or name and delivery date of the job; foil, sheet format and number of sheets of each part. The
        customer is optional.
      - Completed jobs move to a tab of their own, where a completion can be undone. They are deleted automatically after a
        period that can be set in the options, by default 2 years after the last part was completed. Use the task
        for deleting of the idea Feedback, if it exists already.
      - A foil can be deleted although an open job needs it. The part keeps the name and is marked until another foil is
        selected.
      - Proposed, not confirmed: parts follow a renamed foil, as orders do; only open parts are marked when their foil is
        deleted; undoing a completion restarts the period with the next one; before a shorter period is saved, the page
        says how many jobs it would delete; a new job starts as normal with one empty part.
   2. Finishing (medium, needs Jobs with parts): maintain a list of finishing types in the options and select several for
      each part. Store the selected text with the part, so that old jobs stay readable when a type is removed.
   3. Manual order (medium, needs Jobs with parts): move single parts, with the same order in all browsers. Open: where a
      new urgent job goes in a list that was already ordered by hand.
   4. Show consumption (small, needs Jobs with parts): show the length in meters and the approximate number of rolls for
      each part. The length of a roll is only known for categories with a price. Open: which side of the sheet runs along
      the foil, and whether to add waste.
   5. Check stock (medium, needs Show consumption): warn when the rolls will probably not be enough for all open parts,
      taking open orders into account.
   6. Plan as PDF (small, needs Manual order): print the list in its order.
4. AI foundation (medium): connect an AI service. It must be possible to turn it off, because its use needs a permission
   for compliance reasons. Get that permission before starting on this idea or one that needs it.
5. Delivery note scanning (large, needs the AI foundation): read foils and amounts from a photo or scan with AI and
   prefill the delivery.
6. Job slip scanning (medium, needs delivery note scanning and the step Jobs with parts of job planning): read the paper
   slip of a job from a photo or scan in the same way and prefill a new job with its parts. The user checks and completes
   the data before saving. The slips contain names of customers, so the permission for the AI service must cover them.
   Open: whether the slips are printed or written by hand, and whether they always look the same.
7. Demand forecast (large, needs the AI foundation): suggest needed amounts with AI.
8. AI help for job planning (large, needs job planning and the AI foundation): support the user in planning the
   jobs.
