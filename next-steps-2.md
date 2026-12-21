# Adding Clojure 1.11's functions to MAGIC

## Prompt

> Start looking at the next item about 1.11 functions.
> Tell me how to add those functions to MAGIC.
> I prefer to copy over code from ClojureCLR completely, it's just simpler that way.

## Findings

#271 (merged) adds every `:added "1.11"` function in ClojureCLR's `core.clj` (`../clojure-clr/Clojure/Clojure.Source/clojure/core.clj`) except `seq-to-map-for-destructuring`.
Still missing: `clojure.math`, and ClojureCLR's 1.12/1.13 additions (`partitionv`, `partitionv-all`, `splitv-at`, the `stream-*` functions, `tap->`, …); the suite tests none of them.

## Decisions

1. **Copy each form from ClojureCLR verbatim, `;;;` comments included.**
   Simpler than adapting, and keeps the stdlib diffable against ClojureCLR.
2. **Port ClojureCLR's `ULongOps` and `ClrDecimalOps` into MAGIC's `Numbers.cs`** (batch 2.1).
   Without them, boxed math on `System.Decimal` gives wrong answers and unsigned results come back as `Int64`.
3. **Build and test in the main checkout.**
   Nothing else uses its `nos` now.

## Next steps

- [ ] **Batch 2.1 (PR C, #274): MAGIC's fork has no `ULongOps` or `ClrDecimalOps`, so it lacks ClojureCLR's `ulong` and `System.Decimal` arithmetic.**
  Also unported from the same ClojureCLR commit as `abs` (`5e1b627d`): the `ulong`/`decimal` variants of `abs` and the `Math.Max`/`Math.Min` tidy of `max`/`min`.
  Suite impact: `num.cljc:50` expects `(num (byte 1))` to be `System.UInt64` under `:cljr`; MAGIC returns `System.Int64`.
  Wrong results: the fork's `Numbers.ops` (`Numbers.cs:1396`) has no `decimal` or unsigned case, so both fall to `LONG_OPS` and `Util.ConvertToLong`.
  A mono probe of `magic-unity/Runtime/magic/Clojure.dll` gives `add(1.5M, 1L)` → `2` (Int64), `equiv(1.5M, 1L)` → `true`, `isZero(0.5M)` → `true`, `lt(1L, 1.5M)` → `false`, `add(ulong.MaxValue, 0L)` → `-1`, `addP(ulong.MaxValue, 1UL)` → `0`; nothing throws.
  Upstream, CLJCLR-101's runtime parts: 1 (`37f2c2a0`, `BigDecimal.ToDecimal`, missing from the fork; `d7b17079`, the Ops classes), 3 (`cd13d296`, ulong overflow check), 5 (`a8e01aa6`, the overloads, mixed with a reorganisation of `Numbers.cs`); later fix `1863ba46` (`minus` on ulong).
  Parts 4 (`a3327159`, unsigned constant emission) and 6 (`61d373c6`, unsigned intrinsics) change ClojureCLR's compiler; MAGIC's compiler needs its own equivalent. Part 7 (`23e1371f`) is #276's.
  Not fixed by the port: `(+ UInt64/MaxValue 0)` is `-1N` in ClojureCLR too; for `ulong` the port fixes result types, not that overflow.
  What the port involves:
  - The `ULongOps` and `ClrDecimalOps` classes, with their singletons `ULONG_OPS` and `CLRDECIMAL_OPS`.
  - `opsWith(ULongOps)` and `opsWith(ClrDecimalOps)` in the `Ops` interface, `OpsP` and every existing Ops class, following the promotion table in the comment above ClojureCLR's `Ops` (L+UL → BI, L/UL+CD → CD, CD+R/BI → BD). Nothing outside `Numbers.cs` implements `Ops`.
  - `ops()` dispatch: `ulong`, `uint`, `ushort`, `byte` → `ULONG_OPS`; `decimal` → `CLRDECIMAL_OPS`.
  - The `yops is ULongOps` special cases in `minus` and `minusP` (ClojureCLR `Numbers.cs:611`, `:689`, `:804`).
  - The public static `ulong` overloads (`add(ulong, ulong)`, `addP`, `minus`, `multiply`, `quotient`, `equiv`, `lt`, `num(ulong)`, the `unchecked_` ones, …), which `ULongOps` calls.
  - `abs` in the two classes, plus `abs(ulong)` and `abs(decimal)`.
  - The fork already has `Util.ConvertToULong` and `Util.ConvertToDecimal`.
  Risks to check:
  - The new public `ulong` overloads can change which `Numbers` method MAGIC's interop picks at typed call sites, i.e. compiled output; if so, `bb dev-compiler` too.
  - `hasheqFrom` already hashes `ulong` like `long` (`Numbers.cs:1422`); check hashes stay consistent with the new `equiv`, which compares L and UL through BigInt.
  - #264 (CLJCLR-253 fast paths) rewrites the same `ops()`: whichever lands second rebases onto the other.
  Tests: ClojureCLR's `Clojure.Tests/clojure/test_clojure/clr/added.clj` has decimal cases (`quot`, overflow); the probe above's cases belong in `bb test-runtime`.
  Same PR: port `bb9ccba2` (CLJ-1832), so the boxed `unchecked-*` methods stop delegating to the checked ones (`issue-unchecked-boxed.md`).
  Next: port as a `fix(runtime)` commit (#274) with the paired Unity `Clojure.dll` refresh; then the `abs` variants and the `max`/`min` tidy.
- [ ] **Half the new functions have no MAGIC-side test; the suite is their only coverage.**
  #271 added `parse-long`, `parse-double` and `parse-uuid` tests to `magic-compiler/test/magic/test/stdlib.clj`, and `abs` tests to `Csharp.Tests/LibTests/NumbersTests.cs`.
  Untested in MAGIC: `NaN?`, `infinite?`, `parse-boolean`, `random-uuid`, `update-vals`, `update-keys`, `iteration`.
  Next: decide whether the suite is enough for them.
- [ ] **Optional: `clojure.math`.**
  A new namespace outside the clojure.core family; untested by the suite.
  Next: port from ClojureCLR's `clojure/math.clj` if a consumer needs it.
- [ ] **Deferred: `seq-to-map-for-destructuring`.**
  Only works with `destructure` (MAGIC `core.clj:4480`) changed to call it instead of `PersistentHashMap/create`.
  That is 1.11's trailing-map keyword-arguments feature, and it changes how every `& {:keys …}` function compiles; riskier, and untested by the suite.
