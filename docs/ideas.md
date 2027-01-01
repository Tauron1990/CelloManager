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

1. Job planning (large, group of 5 steps): plan the jobs for applying the film, which are on paper today. The user
   decided:
   - A job has a number or name, a customer, a delivery date and an urgency, shown like the colored sleeves of the paper
     slips and as a word: white is normal, yellow is quick and red is urgent. Date and urgency apply to the
     whole job.
   - A job has one or more parts, for example a cover and an insert. Each part has its own foil, one or two laminated
     sides, sheet format, number of sheets and finishing. Parts, not jobs, are put in order and completed; a job is
     completed when all its parts are.
   - The stock stays in whole rolls. The consumption of a part is only shown, never booked.
   - The finishing is only shown. The user estimates its duration, so no date is calculated from it.

   Jobs with parts exist already, see `docs/features/jobs.md`. The remaining steps build on them.

   Steps:
   1. Finishing (medium): maintain a list of finishing types in the options and select several for
      each part. Store the selected text with the part, so that old jobs stay readable when a type is removed.
   2. Manual order (medium): move single parts, with the same order in all browsers. Open: where a
      new urgent job goes in a list that was already ordered by hand.
   3. Show consumption (small): show the length in meters and the approximate number of rolls for
      each part. The length of a roll is only known for categories with a price. The length of the sheet runs along
      the foil (`docs/features/jobs.md`, R9); open is whether to add waste.
   4. Check stock (medium, needs Show consumption): warn when the rolls will probably not be enough for all open parts,
      taking open orders into account.
   5. Plan as PDF (small, needs Manual order): print the list in its order.
2. AI foundation (medium): connect an AI service. It must be possible to turn it off, because its use needs a permission
   for compliance reasons. Get that permission before starting on this idea or one that needs it.
3. Delivery note scanning (large, needs the AI foundation): read foils and amounts from a photo or scan with AI and
   prefill the delivery.
4. Job slip scanning (medium, needs delivery note scanning): read the paper
   slip of a job from a photo or scan in the same way and prefill a new job with its parts. The user checks and completes
   the data before saving. The slips contain names of customers, so the permission for the AI service must cover them.
   Open: whether the slips are printed or written by hand, and whether they always look the same.
5. Demand forecast (large, needs the AI foundation): suggest needed amounts with AI.
6. AI help for job planning (large, needs job planning and the AI foundation): support the user in planning the
   jobs.
