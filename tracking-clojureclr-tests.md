# Tracking ClojureCLR's tests

## Why the upstream tests weren't used

The history shows what happened, but not why:

1. **Feb 2020:** Ramsey Nasser started `magic.test.*` as tests for compiler features,
   each checked by comparing ClojureCLR's result (Nostrand then ran ClojureCLR) with MAGIC's through `magic.api/eval`.
2. **May 2020 (`1e7d9bff`):** he copied ClojureCLR's `Clojure.Tests` into `magic-compiler/tests/`,
   and made a few MAGIC-specific edits in July.
3. **Sep 2020 (`8e8ae98d`):** the commit that split ClojureCLR into `clojure-runtime` says
   "Clojure.Tests (lives in the MAGIC repository)",
   so the intent was to keep it.
4. **But nothing ever ran it.**
   Its runner was ClojureCLR's own `run_test.clj`.
   That needs the tools.namespace, test.generative and test.check DLLs and an exclusion env var,
   and no `bb` task, `test.clj` or CI step ever called it.
5. **June 2026 (`e3996157`):** it was removed as "dormant",
   by then a six-year-old snapshot.

So the structure didn't *need* to change.
The copy was never wired into the build, and the project's own suite grew instead.
Why is a guess (missing dependencies, or too many failures to turn into a pass/fail signal);
neither the commits nor the code say.

## What I'd suggest, to track ClojureCLR more closely

1. **Vendor the upstream suite, pinned and running.**
   Bring back ClojureCLR's `clojure/test_clojure/` as an exact copy pinned to a ClojureCLR commit.
   Sync it with a task, as `bb sync-clojure-clr` already does for the Unity runtime.
   Run it from a `bb` task in CI with a checked-in list of expected failures.
   Then porting a fix is a loop:
   re-sync, see which tests newly fail or pass, and drop entries from the list.
   This is the step that matters most;
   the 2020 attempt failed by stopping before the CI part.
2. **Record the sync point.**
   Store which ClojureCLR commit `clojure-runtime`, the stdlib and the tests are synced to.
   ClojureCLR names its ports "Update to Java commit … : CLJ-NNNN …",
   so `git log <pin>..` in `../clojure-clr` gives the list of ports to consider.
3. **Keep `magic.test.*` for MAGIC-only behaviour:**
   codegen and IL2CPP-sensitive cases.
   Upstream behaviour gets tested by the vendored suite instead of being rewritten by hand.
4. **Name the upstream counterpart in analyzer parsers,**
   as `parse-fn*`'s docstring does ("matching upstream FnExpr").
   Then a diff to `FnExpr.cs` points straight to the MAGIC function to change.

The main cost is step 1:
the first run will probably have many failures,
and sorting each into "MAGIC bug" or "intended difference" (`docs/clojure-divergences.md`) is the real work.
