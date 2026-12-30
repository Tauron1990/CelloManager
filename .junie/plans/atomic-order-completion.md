---
sessionId: session-261225-180329-2duh
---

# Requirements

### Outcome
Complete an order atomically: deleting the order and applying every inventory change either all persist or all roll back. A failed completion remains retryable, and its in-memory caches remain unchanged.

Preserve completion without applying inventory, creation of missing inventory items, and the existing public `CompledOrder` API. No database migration or unrelated project-reference changes are needed.

# Technical Design

### Current implementation
`NewUI/CelloManager.Core/Logic/Foil/OrderManager.cs` deletes an order before issuing individual inventory updates through `SpoolRepository`. Each operation becomes a separate `DatabaseWorkitem`; `Reimpl/CelloManager.Data/DataOperationManager.cs` saves each item in a fresh EF Core context and propagates failures. `SpoolRepository` publishes successful writes through DynamicData caches.

### Proposed changes
- Add `Task<bool> CompleteOrder(PendingOrder order, bool skipApplying)` to `SpoolRepository`. Submit one `DatabaseWorkitem` that checks the order exists, prepares its deletion and all applicable spool inserts/updates, and lets the worker perform one `SaveChangesAsync`. Use EF Core SQLite's transaction for the multi-write save; report errors through the existing `ErrorDispatcher` and propagate them to the caller.
- Calculate inventory changes from current database state inside the work item, accumulating repeated spool entries. Preserve existing spool fields and initialize missing spools with `SpoolAmount.NotSet` for the required amount. A missing order produces no inventory changes.
- Coordinate completion with `AddOrder`, both `Delete` overloads, `UpdateSpool`, and `Replace` using a repository-owned asynchronous gate spanning database work and cache publication. Release it on every failure; publish changed spools and remove the order only after a successful save. This coordinates operations within this repository instance, not stale values prepared by callers or external database writers.
- Have `OrderManager.CompledOrder` call the batch once and log completion only when it succeeds. Keep the two existing observable caches; their notifications need not be a single cross-cache event.

### File structure
- Modify `NewUI/CelloManager.Core/Data/SpoolRepository.cs` and `NewUI/CelloManager.Core/Logic/Foil/OrderManager.cs`.
- Add focused tests in `NewUI/CelloManager.Core.Tests/OrderCompletionTests.cs`, following the disposable SQLite setup in `DataOperationManagerShutdownTests.cs`.

### Interaction
```mermaid
graph LR
    OrderManager --> SpoolRepository
    SpoolRepository --> DatabaseWorkitem
    DatabaseWorkitem --> SQLite
    SpoolRepository --> DynamicDataCaches
```

# Testing

### Validation
Use an isolated SQLite database and fresh contexts/repository instances for reload assertions; never access the user's application database. Run `dotnet test .\NewUI\CelloManager.Core.Tests\CelloManager.Core.Tests.csproj` and a focused build if available.

### Scenarios
- Seed a two-item order and instrument SQLite to fail specifically on the second inventory insert/update, confirming the first write was attempted. Assert failure propagates, caches have no completion changes, and a fresh reload retains the order and both original inventory values. Disable the fault and verify a retry completes exactly once.
- Verify successful completion updates existing and missing items, including repeated entries; skip-apply deletes only the order; a missing or concurrently completed order cannot apply inventory twice.
- Exercise competing repository mutations and a failed batch to check gate release and committed database/cache consistency. Preserve existing worker shutdown and error behavior.

# Delivery Steps

### ✓ Step 1: Add atomic repository completion
The repository can complete an order using one transactional database work item and publish caches only after success.

- Add the completion batch and error reporting in `SpoolRepository.cs`.
- Coordinate relevant order and spool mutations with an asynchronous gate, including failure-safe release.
- Add isolated SQLite tests for repository success, skip-apply, missing inventory, duplicate entries, and concurrent completion.

### ✓ Step 2: Route order completion through the batch
The existing order workflow uses the atomic batch and a failed second inventory write leaves the order retryable.

- Replace the delete-then-update loop in `OrderManager.CompledOrder` with the repository operation while retaining its public contract and success logging.
- Add the deterministic second-write failure, cache, reload, retry, and competing-mutation regression tests in `OrderCompletionTests.cs`.
- Run the core test project directly and report any pre-existing build or environment blockers separately.