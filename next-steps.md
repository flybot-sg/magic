# Running clojure-test-suite against MAGIC

## Prompt

> See @../clojure-test-suite/ .
> I want to extend this to test MAGIC too, what do you think?
> Give me a preliminary sketch/brief/analysis of the usefulness, the implications, the way to test MAGIC, etc.
> I will not be committing this upstream, this will be local only for now as MAGIC is still buggy.

## Why

The suite's expected values are what Clojure on the JVM returns, written by people outside MAGIC.
MAGIC's own `bb test` mostly checks compiler mechanics (emission, interop, flags);
this suite checks what `clojure.core` returns, function by function, which MAGIC has no equivalent for.

## Decisions

1. **MAGIC's reader keeps emitting `:cljr`; MAGIC-only differences go in a known-failures file next to the runner, not in the tests.**
   `clojure-runtime/Clojure/Lib/LispReader.cs:156`.
   Revisit a `:magic` reader feature later.
2. **Run ClojureCLR alongside MAGIC as a third column.**
   MAGIC's runtime is a fork of ClojureCLR, so "ClojureCLR passes, MAGIC fails" isolates compiler bugs and fork drift,
   while "both fail" means a CLR platform difference or a suite issue.
3. **Test the AOT path as well as the in-memory (Mono eval) path.**
   AOT: compile the test namespaces into DLLs, then load them in a fresh process.
   IL2CPP is deferred.
4. **Run both production and dev compiler flags.**
   The sets of `nos build` and `nos test` (`magic-deps/magic/deps/magic_edn.clj`); they differ only in `*direct-linking*` and `*strongly-typed-invokes*`, on in production.
5. **One process for the whole run is acceptable for now.**
   State can leak between namespaces; split into chunks later if it causes confusing results.
6. **The runner is temporary: remove it once MAGIC loads every namespace.**
   It exists because stock runners require every namespace before running any, so one compile failure aborts the run:
   `nos test` (`nostrand/nostrand/tasks.clj:229`) and dmiller's test-runner behind `cljr -X:test` alike.
7. **Preliminary (to revisit): after the runner goes, `nos test` and `nos build` replace it.**
   - Known failures: a `magic.edn` in the suite listing failing `deftest`s under `:test :exclude-vars` (`nostrand/nostrand/tasks.clj:209`); `nos test` exits 1 on any other failure.
     Each entry hides every assertion of its function (one `deftest` per function), so a worse failure there goes unnoticed; acceptable because the list only shrinks.
   - AOT: change `nos` so `nos build` / `nos build :dev` work with the suite.

## Setup

- **ClojureCLR:** global dotnet tools at the latest versions, not CI's pins: `Clojure.Main` 1.12.6, `Clojure.Cljr` 0.1.0-beta3.
  Deliberate: MAGIC's stdlib is being ported from the latest ClojureCLR, so that is the version to compare against.
  `~/.dotnet/tools` is on PATH in zsh (`~/.zshrc`) and fish (`fish_add_path`). Run with `cljr -X:test`.
- **MAGIC runner:** `clojure-test-suite/magic/runner.clj`, uncommitted on the suite's `main`.
  - `nos magic/runner.clj eval <production|dev>` loads `test/` from source.
  - `nos magic/runner.clj compile <flags> <dir>` then `run <flags> <dir>` is the AOT path; `run` has only `<dir>` on the load path, so a namespace without a DLL fails as `no DLL` instead of falling back to source.
  - Optional trailing namespaces limit the run.
  - Loads each namespace separately, on a future's thread under `clojure.main/with-bindings`; one still running after 60s is recorded as `{:timeout-ms 60000}` and left behind.
  - stdout is one `ns result` pair per line, readable as one EDN map; the clojure.test report of a failing namespace goes to stderr.
  - `MAGIC_DEBUG_LOAD=1` makes MAGIC print, per namespace, whether it loaded the DLL or the source; use it to confirm an AOT `run` loads from `<dir>`.
- **`bb test-magic [configs...] [--magic <checkout>] [--update]`** (`clojure-test-suite/magic/test_magic.clj`, task in `bb.edn`): runs the runner per config and diffs against `magic/known-failures.edn`.
  - Configs: `eval:dev`, `eval:production`, `aot:dev`, `aot:production` (default: all four). `aot:<flags>` is `compile` then `run`; a namespace that fails to compile is recorded as its `:compile-error`.
  - `--magic <checkout>` runs `<checkout>/nostrand/bin/Release/net48/nos` (the script a build leaves there, which runs `NostrandMain.exe` beside it); default is the `nos` on PATH, which symlinks to the main checkout's.
    Verified: each checkout's `nos` loads `Clojure.dll`, `clojure.core.clj.dll` and `magic.core.clj.dll` from its own `nostrand/bin/Release/net48/`, none from the other (main vs `magic-3`).
  - `magic/known-failures.edn`: per config, per namespace, the runner's result for every namespace that is not clean, `:skip` lists included. Generated; `--update` rewrites the configs that ran and exits 0.
  - Regression: fewer passes, more fails or errors, a newly skipped var, a new `:load-error`, `:compile-error` or `:timeout-ms`, or a known namespace not run. Count and skip comparisons apply only when the known result ran its tests, so a namespace that loads after a `:load-error` is an improvement whatever it fails or skips. A var no longer skipped is an improvement; other differences (error text) print as changed. Exits 1 on any regression.
  - Interim, while the runner exists (Decision 7). No `cljr` column yet (deferred).
  - Expect regressions from half-ported functions: a skip-only namespace becomes `new-load-error` if its function is added but does not compile yet.
  - Last rewritten 2026-12-14 from runs of all four configs on the main checkout, the runs in the Results table. The build had `develop` 59e29c51's source, its runtime built from the pre-merge `7d6fb46b`. A rerun of `aot:production` on 2026-12-15 matched except `loop`, which compiled.
- **Current build:** `bb test-magic` measures whatever the main checkout's `nostrand/bin` holds, so run `bb build-runtime` after switching branches.
- **Results:** `clojure-test-suite/target/magic/<checkout>/` (gitignored), `<checkout>` being the directory name of the MAGIC checkout `nos` loads from: `<step>-<flags>.edn`/`.err`, DLLs in `aot-<flags>/`.

## Results

| | ClojureCLR | MAGIC dev, eval | MAGIC dev, AOT | MAGIC prod, eval | MAGIC prod, AOT |
|---|---|---|---|---|---|
| Time | 2m22s | 3m28s | 3m13s compile + 20s run | 7m13s | 4m compile + 3m21s run |
| Clean | 325 | 288 | 287 | 282 | 281 |
| Failing tests | 0 | 27 | 27 | 29 | 29 |
| Load or compile errors | 0 | 10 | 11 | 11 | 12 |
| Timeouts | 0 | 0 | 0 | 3 | 3 |
| Assertions (pass / fail / error) | 9718 / 0 / 0 | 9189 / 47 / 27 | 9131 / 47 / 27 | 9055 / 48 / 36 | 8997 / 48 / 36 |

- ClojureCLR passes everything, so every MAGIC failure is MAGIC-specific: a compiler bug or drift in the fork.
- Every namespace that loads in both MAGIC modes gives the same counts; AOT differs only in what compiles.
- Production differs from dev in 5 namespaces: `await`, `deref`, `promise` time out; `some-fn` and `with-redefs` fail.
- MAGIC times are from the 2026-12-10 runs; where the 2026-12-14 runs were timed, they matched within seconds. Production times include 3 min of timeouts; prod eval also shared the CPU with other runs.

## Findings

Symptoms, except where a cause is linked.

- **Missing Clojure 1.11 functions** (19 load errors, 7 skips): added by #271 (merged).
- **Expected failures, kept in `known-failures.edn`:** `abs` and `re-find`, whose `:cljr` rows pin ClojureCLR (a throw on `Long/MIN_VALUE`; `""` for a group that did not participate), where MAGIC follows the JVM.
- **Load or compile errors, both modes:**
  - `byte`, `int`, `long`, `short`, and with #271 also `double`, `float` (before, `NaN?` blocked them): `InvalidCastException`.
  - `aset`: Keyword to Int32 conversion. clj-kondo also flags a reader-conditional syntax error at `test/clojure/core_test/aset.cljc:128`; check first.
  - `empty`: "Local __extmap not bound" (a `defrecord` problem).
  - `reify`: "Cannot recur out of try".
  - `type`: `GetMethods` called on a keyword.
  - `loop`, nondeterministic in every config: "Local x#… not bound, could not compile!" at `loop.cljc:16`; the same `nos magic/runner.clj eval dev clojure.core-test.loop` failed once and passed (49 assertions) once in a row.
- **AOT-only compile errors:**
  - `cond->`, both flag sets: "Type '…cond-minus-gt$<fn>__1' was not completed".
- **Production flags only:**
  - Hangs: `await`, `deref`, `promise` (see ticket).
  - `some-fn`: 9 errors, `InvalidCastException` in `invokeStatic`, e.g. `((some-fn even?) 1)`.
  - `with-redefs`: `(with-redefs [add-one …] (add-one 2))` still calls the original. Likely direct linking bypassing the var, which JVM Clojure's direct linking does too (inferred, unverified); if so, expected rather than a bug.
- **Failing tests:**
  - `case`: 13 failures; nearly every type (symbol, keyword, `1`, `3.0`, `1/2`, `\a`, `true`, `##Inf`, lists) falls through to `:default`. Possibly the hashing in sparse-case (inferred).
  - Numeric: `<` and `>` error outright; failures in `=`, `==`, `not=`, `with-precision` (17 errors), `bigdec`, and the predicates `pos?`, `neg?`, `zero?`, `number?`, `integer?`, `rational?`. Points at the numeric tower and `BigDecimal`/ratio handling.
    Traced so far: `quot`, `rationalize` and, with #271, `mod`, `rem`, `num`: #275 (fixed in #278, merged). `num`'s 3 remaining failures: #274 (`System.Decimal` and `ulong` math), #276 and #277 (chars; `next-steps-3.md`).
    `bigdec` and `rationalize` of a double: they read its exact binary value, where the JVM reads its shortest decimal (`issue-bigdec.md`, unfiled).
  - Others with one or two: `aclone`, `contains?`, `destructure`, `eval`, `ex-info`, `filter`, `nthrest`, `transient`.
  - `clojure.string/split` (5) and `split-lines` (1).

## Next steps

- [ ] **`await`, `deref` and `promise` hang under production flags, in-memory and AOT alike; dev flags pass.**
  All compile; the hang is in their tests, at 0% CPU, so likely a deadlock.
  Next: run them with each of `*direct-linking*` and `*strongly-typed-invokes*` flipped (the runner only takes whole flag sets, so this needs a one-off command) to find the trigger, then narrow to the hanging test form.
- [ ] **Create the local branch in `clojure-test-suite`** (user) for `magic/`, before committing the runner (`next-steps-3.md`); its files are staged on `main`.
- [ ] **Trace the root causes of the findings**, starting with `case` and the numeric failures; each becomes a MAGIC issue with the failing test as the reproduction.
  `loop` too: `known-failures.edn` (develop `170de891`) has it failing in eval:production and aot:dev, and other runs in eval:dev and aot:production.
