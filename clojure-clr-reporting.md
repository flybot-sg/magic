# ClojureCLR: bugs to report upstream

Behaviour MAGIC inherited from ClojureCLR that differs from JVM Clojure, and that is worth a report to [ClojureCLR](https://github.com/clojure/clojure-clr).
Most come from `docs/clojure-divergences.md`; that doc records what MAGIC does, not what to report, so the two lists differ.

## To report

From `docs/clojure-divergences.md`:

- `abs` throws `OverflowException` on `Long/MIN_VALUE`, against its docstring.
- `(num nil)` throws, a regression from CLJCLR-189; the JVM returns `nil`.
- `parse-long` accepts surrounding whitespace.
- `parse-double` rejects or misreads the rows in the doc's table, e.g. `"1,5"` → `15.0`, `"1e400"` → `nil`.
- `parse-uuid` accepts every .NET GUID format and surrounding whitespace.
- `re-matches` anchors as `^pattern$`, so it matches before a final newline and takes `a` from `a|ab`; a group that did not participate is `""`, not `nil`.
- `rationalize`, `bigdec` and `bigint` read a double's exact binary value, not its `Double.toString` decimal.
- `BigDecimal.Create(double)` gives a subnormal the implicit leading bit; link #283 and #284.

Not in the doc:

- `quot`, `rem` and `mod` throw on `Long/MIN_VALUE` and `-1`; see `issue-quot-min-value.md`.
- A string passed where a double or long is expected is parsed, so `(NaN? "NaN")` is `true` (#282).
- `RT.classForName` throws on an unloadable assembly name; see `new-follow-ups.md`.
- `DivideReturnsReducedRatio` in `Csharp.Tests/LibTests/NumbersTests.cs` passes a bare boolean to `Expect`, which asserts nothing.

## Not to report

- `parse-long` skipping a trailing NUL and accepting only ASCII digits, and .NET's numbering of named regex groups: host traits MAGIC keeps too.
- `quot` dropping a BigDecimal's scale: CLJCLR-172 covers it; at most, comment there that `DivideInteger` needs its `preferredExp` restored.
- Missing `ulong` and `decimal` arithmetic: MAGIC's drift, not ClojureCLR's (#274).
- Boxed `unchecked-*` checking overflow: ClojureCLR fixed it in `bb9ccba2`; MAGIC has not ported it.
