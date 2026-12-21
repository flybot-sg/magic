# Enhancements to do

The reloader now lives in the `magic` repo, under `magic-unity/Editor/Reload/`.
Every item below is about `ClojureReloader.cs` or `DebouncedFileWatcher.cs` there.

## Reload in dependency order, not save order

`Poll` reloads the paths `TakeSettled` hands it in no particular order, and there is no namespace graph.
Saving a dependent file along with its dependency can evaluate it against the dependency's *old* definitions.
`(:require [b])` does not help: `b` is already in `*loaded-libs*`, so requiring it is a no-op.

Two shapes, verified against the real runtime (2026-09-01):

- **`a` refers to something only the new `b` defines**: `a` throws `Unable to resolve symbol`, logs `Reload failed`, and is not retried until it is saved again.
  The `magic-unity` README documents this one.
- **`a` uses a macro from `b`** (or `definline`, `deftype`/`defrecord`, a compile-time constant): `a` logs a successful reload but keeps the old expansion.
  The README does not mention this one.
  Plain `defn` calls are immune, since var indirection picks up the new `b` at call time.

Sorting cannot fix it: no order the watcher can compute would know that `a` depends on `b`.

- **Real fix:** `clojure.tools.namespace`, to build the graph, sort the settled set and reload dependents.
  Open question: whether it runs on the CLR at all. Check before costing it.
- **Cheaper option:** when a changed namespace defines macros or types, reload its consumers too.

## Cap the work per tick

`Poll` evaluates every settled path plus every due retry in one call, so a `git checkout` can freeze the editor for seconds.
Edits made while nothing calls `Poll` also pile up in `_pending` and all evaluate on the first tick.
`TakeSettled` removes what it returns, so the cap belongs there: an overflow queue in the reloader just moves the problem.

## Don't re-arm on buffer overflow

`DebouncedFileWatcher.OnError` treats every error as a broken watch: it toggles `EnableRaisingEvents`, and drops the root if that fails.
For `InternalBufferOverflowException` the watcher is still alive.
Disabling it discards buffered events plus anything arriving in the gap, and a failed re-enable would tear down a healthy root.

Log only on overflow, and keep toggle-then-give-up for everything else.
Don't rescan the roots on overflow: that would reload every watched file, including `hjd.loop-frame`, which is a known landmine.
Low priority: the burst has already lost events either way, and saving again recovers.

## Re-arm a dropped root, or leave it re-addable?

`OnError`'s give-up path removes the dead root so that `AddRoot` could re-arm it, but nothing calls `AddRoot` after construction.
The root stays unwatched until a new `ClojureReloader` is built.
Any automatic recovery belongs in the reloader, not in the watcher.

## Guard the caller-supplied logger

The logger must not throw, which is documented but not enforced.
`DebouncedFileWatcher.OnError` logs from a ThreadPool thread, where an escaping exception is process-fatal.
Wrapping the delegate once in the `ClojureReloader` constructor, before it is passed to the watcher, covers every call site.
Not urgent: `integrated` passes `Debug.Log`, which does not throw.

## Decisions that still hold

- **The reloader owns retries, not the watcher.**
  The budget counts read attempts (`MaxReadAttempts`, `RetryBackoffMs`).
  An earlier time window was used up by the writer's own saves, so a burst could lose its final save.
- **A due retry checks `IsPending` first.**
  If a newer save is queued, the retry is dropped: the settled drain is the retry, with fresher content and a clean budget.
- **One consumer only.**
  A hand-out is a plain removal, so a save during a long evaluation makes the path eligible again and it evaluates twice.
  That is deliberate, since freshness wins.
  A second consumer, or showing which paths are reloading, would need in-flight state in the watcher.
