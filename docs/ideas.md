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

1. Print button for the job plan (small, needs Plan as PDF from job planning): a button "Drucken" beside "Plan als PDF"
   that opens the PDF in the print dialog of the browser. The user still confirms the printer there, because browsers do
   not print silently. Where the browser cannot print a PDF from a page, which is likely on phones and tablets, saving
   the file remains the fallback. Check it in the browsers in use, over plain HTTP. `docs/features/pdf-download.md`
   excludes printing from the program so far. Open: whether the other PDFs get the button too.
2. Better sorting of the jobs (large, group of 1 step so far, needs job planning): improve how the open parts are sorted
   automatically. Today only the urgency, the delivery date and the name count. Pinning a part to its place
   (`docs/features/jobs.md`, R42) must stay possible. The user wants to collect further improvements here.

   Steps:
   1. Multiple machines (large): plan the parts for several machines. Specified and approved in `docs/features/jobs.md`,
      R82 to R99. It stays here for now because the user wants to keep the group.
3. AI features (large, group of 5 steps): support the work with an AI service. The use of the service needs a permission
   for compliance reasons. Get that permission before starting on any of these steps.

   Steps:
   1. AI foundation (medium): connect an AI service. It must be possible to turn it off.
   2. Delivery note scanning (large, needs the AI foundation): read foils and amounts from a photo or scan with AI and
      prefill the delivery.
   3. Job slip scanning (medium, needs delivery note scanning): read the paper slip of a job from a photo or scan in the
      same way and prefill a new job with its parts. The user checks and completes the data before saving. The slips
      contain names of customers, so the permission for the AI service must cover them. Open: whether the slips are
      printed or written by hand, and whether they always look the same.
   4. Demand forecast (large, needs the AI foundation): suggest needed amounts with AI.
   5. AI help for job planning (large, needs job planning and the AI foundation): support the user in planning the jobs.
4. Plugins (large): add new functions as separate files, without a new version of CelloManager. The user wants to install
   additions later, not only to switch existing areas off. Much is open:
   - Who writes the plugins, and which functions are the first ones. A concrete first plugin would answer much of the rest.
   - How a plugin gets its pages into the user interface, which runs on the server at first and then as WebAssembly in the
     browser, so the browser has to load the files of the plugin as well.
   - Which services and data a plugin may use, whether it stores data of its own, and how that data is migrated, backed up
     and removed with the plugin.
   - Where plugins are kept, so that an update of CelloManager does not remove them, and what happens to a plugin that
     does not fit the new version.
   - Who may install one. A plugin runs with all rights of the server, so a limit like the one for changing
     feedback may be needed, which is only possible on the PC of the server.
