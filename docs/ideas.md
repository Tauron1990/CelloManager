# Ideas

Loose ideas for future features, one short entry each. Nothing here is decided or approved for implementation. When work
on an idea starts, create its specification in `docs/features/` and remove the entry here.

The list is in the recommended order: small and independent ideas first, then each idea after the ones it builds on. The
effort is a rough estimate.

1. Configurable order thresholds (small): edit the levels that decide from how many missing rolls a foil is ordered, and
   add or remove levels. They are fixed in the code today.
2. E-mail templates (medium): a page of its own with several templates, for example to order other consumables. Before the
   e-mail is created, the user fills in the parameters of the template, such as product or amount.
3. Consumption history (medium): record stock changes, which are not stored today. The demand forecast needs this data, so
   the earlier it starts, the better.
4. Job planning (large): plan jobs for applying the film, based on data still to be determined.
5. AI foundation (medium): connect an AI service. It must be possible to turn it off, because its use needs a permission
   for compliance reasons. Get that permission before starting on this idea or the ones below.
6. Delivery note scanning (large, needs the AI foundation): read foils and amounts from a photo or scan with AI and
   prefill the delivery.
7. Demand forecast (large, needs the consumption history and the AI foundation): suggest needed amounts with AI.
8. AI help for job planning (large, needs job planning and the AI foundation): support the user in planning the
   jobs.
