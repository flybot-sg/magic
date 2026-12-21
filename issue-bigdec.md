Title: `rationalize`, `bigdec`, `bigint` and `biginteger` read a double through its exact binary value, so `(rationalize 0.1)` is not `1/10`
Labels: comp:clojure-runtime, comp:magic-compiler

## Problem

JVM Clojure reads a double or float through `BigDecimal/valueOf`, which goes through `Double.toString`'s decimal: `Numbers.rationalize`, `bigdec`, `bigint` and `biginteger` all call it. MAGIC and ClojureCLR call `BigDecimal/Create`, the exact binary value, like Java's `new BigDecimal(double)`. ClojureCLR's first port ran on J#, which lacked `valueOf(double)`, and the swap stayed.

| Form | MAGIC on Mono | JVM |
|---|---|---|
| `(rationalize 0.1)` | `3602879701896397/36028797018963968` | `1/10` |
| `(rationalize (/ 1.0 3.0))` | `6004799503160661/18014398509481984` | `3333333333333333/10000000000000000` |
| `(bigdec 0.1)` | `0.1000000000000000055511151231257827…M` | `0.1M` |
| `(bigdec (float 0.1))` | `0.1000000014901161193847656250…M` | `0.10000000149011612M` |
| `(bigint 1e23)`, `(biginteger 1e23)` | `99999999999999991611392` | `100000000000000000000000` |

`bigint` and `biginteger` differ only from 2^53 up, where a double cannot hold every integer.

No known consumer calls any of them on a double; `integrated` does not.

## Suggestion

Measured on 200k random doubles under Mono:

| Approach | Size | Disagrees with JDK 19+ | Ratio is not the double's value |
|---|---|---|---|
| `d.ToString("R")` then `BigDecimal.Create(string)` | 1 line | 48% | 0.07% |
| First of `G15`, `G16`, `G17` that parses back to `d` | ~4 lines | 2% | 0.35% |
| Exact search: shortest decimal, at least 2 digits, closest, in `BigDecimal` arithmetic | ~45 lines | 0 | 0 |

The cheap approaches lean on Mono's formatter and parser, which misround, so they sometimes return a ratio that is not the double: worse than today's exact reading. Only the exact search is sound. It was written and tested as below; restore it as `BigDecimal.ValueOf(double)`, Java's name, and call it from `rationalize` (widening a float to a double first), `bigdec`, `bigint` and `biginteger`. It needs #283's exact subnormal reading. JVMs before 19 do not always pick the shortest decimal, so a few doubles also differ between JVM versions.

Test cases that pin the JDK 19+ choice, each `(rationalize x)`: `0.1` → `1/10`; `0.30000000000000004` → `30000000000000004/10^17`; `0.7999999999999999` → `7999999999999999/10^16`, where Mono's `"R"` takes 17 digits; `5e-324` → `49/10^325` and `2.08e-322` → `208/10^324`, the at-least-2-digits rule on subnormals; `1e23` → `10^23`; `1.5` → `3/2`; `(float 0.1)` → `10000000149011612/10^17`, widened to a double; `##NaN` throws `ArithmeticException`.

clojure-test-suite's `:cljr` rows for `rationalize` pin today's exact values; the fix would move MAGIC to the `:default` rows and need `magic/known-failures.edn` updated.

```csharp
// The decimal JDK 19+ Double.toString picks: of the shortest, at least 2 digits, that round to d, the closest.
// Exact BigDecimal arithmetic, since Mono's "R" format is not always the shortest
// and Mono's double parser misrounds some subnormals.
static BigDecimal ShortestDecimal(double d)
{
    if (Double.IsNaN(d) || Double.IsInfinity(d) || d == 0.0)
        return BigDecimal.Create(d);

    double a = Math.Abs(d);
    long bits = BitConverter.DoubleToInt64Bits(a);
    BigDecimal exact = BigDecimal.Create(a);
    BigDecimal below = exact.Subtract(BigDecimal.Create(BitConverter.Int64BitsToDouble(bits - 1)));
    double next = BitConverter.Int64BitsToDouble(bits + 1);
    BigDecimal above = Double.IsInfinity(next) ? below : BigDecimal.Create(next).Subtract(exact);
    BigDecimal half = new BigDecimal(BigInteger.Create(5), -1);
    BigDecimal low = exact.Subtract(below.Multiply(half));
    BigDecimal high = exact.Add(above.Multiply(half));
    bool evenRoundsHere = (bits & 1) == 0;

    BigDecimal result = exact;
    for (uint digits = 2; digits <= 17; digits++)
    {
        BigDecimal down = exact.Round(new BigDecimal.Context(digits, BigDecimal.RoundingMode.Down));
        BigDecimal up = exact.Round(new BigDecimal.Context(digits, BigDecimal.RoundingMode.Up));
        bool downRounds = RoundsTo(down, low, high, evenRoundsHere);
        bool upRounds = RoundsTo(up, low, high, evenRoundsHere);
        if (downRounds && upRounds)
            result = exact.Round(new BigDecimal.Context(digits, BigDecimal.RoundingMode.HalfEven));
        else if (downRounds)
            result = down;
        else if (upRounds)
            result = up;
        else
            continue;
        break;
    }
    return d < 0 ? result.Negate() : result;
}

// Whether a decimal in [low, high] rounds to the double there, under round-half-even.
static bool RoundsTo(BigDecimal c, BigDecimal low, BigDecimal high, bool inclusive)
{
    int l = c.CompareTo(low);
    int h = c.CompareTo(high);
    return inclusive ? l >= 0 && h <= 0 : l > 0 && h < 0;
}
```
