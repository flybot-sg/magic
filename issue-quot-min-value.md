Title: `quot`, `rem` and `mod` throw on `Long/MIN_VALUE` and `-1`, where the JVM returns a value
Labels: comp:clojure-runtime

## Problem

`Numbers.quotient(long, long)` is a plain `x / y` and `remainder` a plain `x % y` ([Numbers.cs#L2536-L2545](https://github.com/flybot-sg/magic/blob/458dadb0e94a1a9b193c3e0e808b71c2696f9970/clojure-runtime/Clojure/Lib/Numbers.cs#L2536-L2545)). Java defines `Long.MIN_VALUE / -1` as `Long.MIN_VALUE` and `Long.MIN_VALUE % -1` as `0`; .NET throws `OverflowException` for both. `mod` calls `rem`, and the compiler emits a call to these two methods for `long` operands, so every path hits them. ClojureCLR has the same code.

| Form | MAGIC on Mono | JVM |
|---|---|---|
| `(quot Int64/MinValue -1)` | `OverflowException` | `Long/MIN_VALUE` |
| `(rem Int64/MinValue -1)` | `OverflowException` | `0` |
| `(mod Int64/MinValue -1)` | `OverflowException` | `0` |

Under IL2CPP the division becomes C++, where it is undefined behaviour and on x86 usually traps with SIGFPE. Whether IL2CPP guards it is unchecked.

## Suggestion

Return `x` from `quotient` and `0` from `remainder` when `y` is `-1`, as `abs` handles `long.MinValue`, and add a `magic-unity-smoke` check next to the `abs` ones.
