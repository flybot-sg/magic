# Clojure divergences: MAGIC, ClojureCLR and the JVM

## Principles

ClojureCLR is a reference, not an authority: many of its divergences are .NET defaults that came with the port.
ClojureScript writes functions from their docstrings rather than translating Java, so where a docstring gives a grammar its version is the better precedent.

## Porting a function

1. Compare JVM `clojure/core.clj`, ClojureCLR's `Clojure.Source/clojure/core.clj` and MAGIC's `magic-compiler/src/stdlib/clojure/core.clj`, with the Java or C# each calls, and ClojureScript's `src/main/cljs/cljs/core.cljs`.
   ClojureCLR marks each Java→.NET swap with a `;;;` comment, e.g. `(Int64/Parse s ...) ;;; Long/Parse`.
2. Check each swap at the edges: min and max values, overflow, whitespace, NUL, separators, sign, case, culture, non-ASCII digits.
   Usual suspects:
   - `Parse` without a `NumberStyles` accepts surrounding whitespace, and for doubles thousands separators.
   - Mono and .NET Core parse differently. Mono is what users run.
   - In a .NET regex, `$` also matches before a final newline; `\z` matches only at the end.
   - IL2CPP translates IL to C++, so IL with defined behaviour (`neg` on `long.MinValue`) can become C++ without it; add a check to `unity-examples/magic-unity-smoke`.
   - Exceptions are the nearest .NET type, e.g. `ArgumentException` for `IllegalArgumentException`, `NullReferenceException` for `NullPointerException`; keep the host's.
     They are expensive on .NET and more so under IL2CPP, so avoid `try`/`catch` as control flow.
3. Look for JVM assertions commented out in ClojureCLR's `Clojure.Tests/clojure/test_clojure/`,
   and for `:cljr` branches in [clojure-test-suite](https://github.com/clojurenative/clojure-test-suite) that differ from `:clj`.
   `:cljr` covers ClojureCLR and MAGIC alike, so a MAGIC-only divergence shows in the suite's `magic/known-failures.edn` instead.
4. Probe both hosts with one `.cljc` file, catching `#?(:clj Throwable :cljr Exception)`:
   - JVM: `clojure -M probe.cljc`
   - MAGIC: from `magic-compiler/`, `mono ../nostrand/bin/Release/net48/NostrandMain.exe probe.cljc`

Record a divergence three ways: a `// Upstream` or `;; Upstream` comment at the line, a test that pins it, and an entry in clojure-divergences.md.
Port upstream's tests verbatim to the same path, so a `diff` against ClojureCLR shows only `// Upstream` hunks; add MAGIC-only tests to the same file, marked.
