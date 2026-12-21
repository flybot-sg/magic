# MAGIC's drift from ClojureCLR and the JVM: work order

## Work order

Across `next-steps*.md` and `new-follow-ups.md`, as of 2026-12-15.
`next-steps.md` holds the suite's setup and findings, `next-steps-2.md` the #274 port plan, `new-follow-ups.md` the `classForName` follow-ups (#267, merged).

### 1. Wrap up the merged stack (#271, #278, #284)

1. [ ] **Open #279's doc PR from `develop`.**
   `docs/clojure-divergences.md` and the `README.md` line are in `wip 279` on `fix/wip`; leave out `wip temp` and `wip temp 2`.
   Drop the `(#280)`, `(#283)` and `(#274)` references: skydread1 asked on #271 to keep issue numbers to commits and PR descriptions.
   Decide whether `clojure-clr-reporting.md` goes in the repo or only drives the upstream reports below.
2. [ ] **File the issue drafts at the repo root.**
   - `issue-bigdec.md`: `rationalize`, `bigdec` and `bigint` read a double's exact binary value, where the JVM reads its shortest decimal.
   - `issue-unchecked-boxed.md`: the boxed `unchecked-*` functions throw on overflow when called as values; upstream fixed it in `bb9ccba2`.
   - `issue-quot-min-value.md`: `quot`, `rem` and `mod` throw on `Long/MIN_VALUE` and `-1`.
   Both `Numbers.cs` permalinks pin `458dadb0`; the merge moved the lines down 34, so re-pin to `59e29c51` as `#L2343-L2358` (`unchecked-boxed`) and `#L2570-L2579` (`quot-min-value`).
3. [ ] **Commit the MAGIC runner in clojure-test-suite.**
   Never committed, all staged: `bb.edn`, `magic/runner.clj`, `magic/test_magic.clj`, `magic/known-failures.edn`, and a `CLAUDE.md` (decide whether it belongs there).
   `known-failures.edn` is staged as is: a 2026-12-14 run on a build with `develop`'s source, confirmed by an `aot:production` rerun (`next-steps.md` Setup).
   Expected changes, nothing to investigate:
   - `abs`, `re-find`: the suite's `:cljr` rows pin ClojureCLR, which MAGIC now departs from.
   - `num`: waits on #274 and #276.
   - `double`, `float`: `NaN?` used to block them; now they hit the same `InvalidCastException` as `byte`, `int`, `long`, `short` (`next-steps.md` Findings).
   - `loop`: its compile error is nondeterministic in every config (`next-steps.md`), so a new `aot:production` entry is noise.

### 2. Fix, in order

1. [ ] **#273: type hints convert values.**
   Behind `parse-uuid` throwing instead of returning `nil`, and `(parse-long 42)` throwing `InvalidCastException`; hits any hinted fn in user code.
   Next: the design decision it waits on.
2. [ ] **#274: port `ULongOps` and `ClrDecimalOps` (`next-steps-2.md`), with the boxed `unchecked-*` port.**
   ClojureCLR has `ULongOps` and `ClrDecimalOps` in `Numbers.cs`; MAGIC's fork has neither, so `System.UInt64` and `System.Decimal` operands fall through to `long` arithmetic.
   Silently wrong today: `add(1.5M, 1L)` → `2`.
   Then the `abs(ulong)`/`abs(decimal)` variants and the `max`/`min` tidy from `5e1b627d`; keep the `abs` tests in `Csharp.Tests/LibTests/NumbersTests.cs` green.
   It rewrites the same `ops()` as #264, so order the two.
3. [ ] **#276, #277: char handling (below).**
   #277 changes hashing and needs the sparse-case bootstrap step; do it after the numeric work so that cost is paid once.
4. [ ] **#282: a string where a number is expected is parsed, so `(NaN? "NaN")` is true.**

### 3. Unfiled: trace, then draft an issue

From the suite (`next-steps.md` Findings), each with its failing test as the reproduction:

- [ ] `await`, `deref`, `promise` hang under production flags; dev passes. Flip `*direct-linking*` and `*strongly-typed-invokes*` one at a time to find the trigger.
- [ ] `case`: 13 failures, nearly every type falls through to `:default`; possibly sparse-case hashing.
- [ ] `byte`, `int`, `long`, `short`, `double`, `float`: `InvalidCastException` on load.
- [ ] `loop`: "Local x#… not bound" at `loop.cljc:16`, nondeterministic.
- [ ] The other load errors (`aset`, `empty`, `reify`, `type`), `cond->` AOT-only, `some-fn` and `with-redefs` under production, and the remaining numeric and `clojure.string/split` failures.

From `new-follow-ups.md`:

- [ ] `types/resolve` re-resolves a `Type` through its `FullName`, so a generic over an eval'd `deftype` fails.
- [ ] `(Stopwatch.)` with no import fails with an internal error instead of reporting the missing type.
- [ ] `test-show-pipeline-sections-filters-dumps` is flaky locally: `temp-dir` reuses `gensym` names across runs.

### 4. Later

- [ ] `DivideReturnsReducedRatio` (`Csharp.Tests/LibTests/NumbersTests.cs:69`) passes a bare boolean to `Expect`, which asserts nothing; ported as-is from upstream. Use `Expect(r.numerator).To.Equal(...)`.
- [ ] Before a CoreCLR host: bind `CompilerActiveVar` as upstream does (`new-follow-ups.md`).
- [ ] Check `util/unloaded-dll-hint` outside `nos`: it reads only `CLOJURE_LOAD_PATH` now (`new-follow-ups.md`).
- [ ] Optional: `clojure.math`, and ClojureCLR's 1.12/1.13 additions (`partitionv`, `splitv-at`, …).
- [ ] Deferred: `seq-to-map-for-destructuring`; it changes how every `& {:keys …}` fn compiles.

### Upstream reports, any time

- [ ] File the ClojureCLR reports listed in `clojure-clr-reporting.md`.
- [ ] Comment on CLJCLR-172: its fix gives `(quot 10.0M 3)` as `3M`, not the `3.0M` its title asks for.
- [ ] Propose the `#if !NETFRAMEWORK` around `RT.cs`'s `DependencyContext` block; it sits uncommitted in `~/gh-repos/clojure-clr` (`new-follow-ups.md`).

Also open: the two `abs` checks in `magic-unity-smoke` have not run on IL2CPP.

## Findings

PR #278 (merged) ports the `quot`, `num` and `rationalize` fixes (#275); PR #284 (merged) keeps Java's scale for `quot` on BigDecimal.
It leaves `num` at 3 suite failures: `(num (byte 1))` returning `Int64` (#274, `next-steps-2.md`), and `\1`, `\a`, which need #276.

| | MAGIC | ClojureCLR |
| --- | --- | --- |
| `(num \a)`, `(let [c \a] (num c))`, `(clojure.lang.Numbers/num \a)` | `97` (#276) | throws |
| `(num (identity \a))`, `(apply num [\a])` | `\a` (#277) | throws |

## Char handling (#276, #277)

- [ ] **A char-typed argument binds to an `Int64` overload, so `(num \a)` returns `97` (#276).**
  `Magic.Binder.SelectMethod` (`magic-runtime/Magic.Runtime/Binder.cs:69`) tries .NET's `Type.DefaultBinder` first, which allows the CLR's char→integer/float widening.
  ClojureCLR's binder has its `Char` widening cases commented out (`Converter.cs` `WideningIntegerConversion`, `23e1371f`); the fork has no `Converter.cs`, `Magic.Binder` replaces ClojureCLR's DLR binding layer.
  `Magic.Binder` also binds the runtime call sites, so a fix changes both.
  Next: decide whether `Magic.Binder` should reject char→numeric before the default binder, and check other overload sets for the same widening.
- [ ] **The fork's `Util.IsNumeric` still counts `Char` as numeric (#277).**
  `Util.IsNumeric(Type)` and `Util.IsPrimitiveNumeric` (`clojure-runtime/Clojure/Lib/Util.cs:885`, `:908`) list `TypeCode.Char`; ClojureCLR dropped it in `b3c72a08`.
  Callers: equality and hashing in `Util.cs`, `RT` indexing (`nth`/`get` on strings and arrays), array constructors in `Numbers.cs`.
  Changes hashing semantics, so the bootstrap needs the sparse-case step (root `CLAUDE.md`).
  Not behind `case`'s 13 suite failures: nearly every type, not just `\a`, falls through to `:default` there.
  Next: port `b3c72a08`'s `Util.cs` part.
