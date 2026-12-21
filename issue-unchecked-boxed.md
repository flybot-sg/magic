Title: `unchecked-add` and the other `unchecked-*` functions throw on overflow when called as values
Labels: comp:clojure-runtime

## Problem

Inlined, `(unchecked-add Long/MAX_VALUE 1)` wraps as on the JVM. Called as a value, through `apply`, `reduce` or a local, the fn body calls the boxed `Numbers.unchecked_add(object, object)`, which MAGIC's fork delegates to the checked `add` ([Numbers.cs#L2309-L2324](https://github.com/flybot-sg/magic/blob/458dadb0e94a1a9b193c3e0e808b71c2696f9970/clojure-runtime/Clojure/Lib/Numbers.cs#L2309-L2324)).

| Form | MAGIC on Mono | JVM |
|---|---|---|
| `(apply unchecked-add [Long/MAX_VALUE 1])` | `ArithmeticException` | `Long/MIN_VALUE` |
| `(reduce unchecked-multiply [Long/MAX_VALUE 2])` | `ArithmeticException` | `-2` |
| `((identity unchecked-subtract) Long/MIN_VALUE 1)` | `ArithmeticException` | `Long/MAX_VALUE` |
| `((identity unchecked-negate) Long/MIN_VALUE)` | `ArithmeticException` | `Long/MIN_VALUE` |
| `((identity unchecked-inc) Long/MAX_VALUE)` | `ArithmeticException` | `Long/MIN_VALUE` |
| `((identity unchecked-dec) Long/MIN_VALUE)` | `ArithmeticException` | `Long/MAX_VALUE` |

This is drift: ClojureCLR fixed it in clojure/clojure-clr@bb9ccba2, its port of CLJ-1832, which adds `unchecked_*` to `Ops` as JVM Clojure 1.10 did.

## Suggestion

Port clojure/clojure-clr@bb9ccba2. It touches the same `Ops` interface as #274 and #264, so order it with them.
