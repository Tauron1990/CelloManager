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

When an idea is removed, renumber the list. Remove it from the "needs" of other entries only once it is implemented.

## List

1. Configurable order thresholds (small): edit the levels that decide from how many missing rolls a foil is ordered, and
   add or remove levels. They are fixed in the code today.
2. E-mail templates (medium): a page of its own with several templates, for example to order other consumables. Before the
   e-mail is created, the user fills in the parameters of the template, such as product or amount.
3. Consumption history (medium): record stock changes, which are not stored today. The demand forecast needs this data, so
   the earlier it starts, the better.
4. Job planning (large): plan jobs for applying the film, based on data still to be determined.
5. AI foundation (medium): connect an AI service. It must be possible to turn it off, because its use needs a permission
   for compliance reasons. Get that permission before starting on this idea or one that needs it.
6. Delivery note scanning (large, needs the AI foundation): read foils and amounts from a photo or scan with AI and
   prefill the delivery.
7. Demand forecast (large, needs the consumption history and the AI foundation): suggest needed amounts with AI.
8. AI help for job planning (large, needs job planning and the AI foundation): support the user in planning the
   jobs.
