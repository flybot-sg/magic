# Clojure divergences: JVM vs MAGIC vs ClojureCLR

MAGIC's runtime and `clojure.core` are a fork of [ClojureCLR](https://github.com/clojure/clojure-clr). ClojureCLR replaces each Java call with the closest .NET call. The two calls do not always agree. For example, Java's `Math.abs` returns the minimum `long` unchanged, but .NET's `Math.Abs` throws on it.

MAGIC is notably used for clients that do run the code on both JVM and ClojureCLR. All their libs are using reader conditionals, sometimes even running on ClojureScript as well. Hence MAGIC tries to match behaviors very closely. We might have made choices that differ from ClojureCLR on how to "match" the JVM behavior.

This page lists where MAGIC differs from JVM Clojure or ClojureCLR, and why. The goal is to help us track the decisions made over time but also serve as a reference for ClojureCLR and eventually other Clojure dialects that also deal with runtime differences.

## How we choose

It is opinionated of course but we believe the least we can do is make the choices as transparent as possible.

1. Match behavior highlighted in the docstring (`clojure.core` has good docstrings for instance).
2. If the docstring is missing or unclear, match JVM Clojure when the cost is reasonable.
3. If not, take inspiration from what ClojureCLR did and if it works well with MAGIC, port it.
4. If ClojureCLR has a bug, or MAGIC's design allows better, write our own fix.

Most importantly, record each choice on this page.

Note: it might take time to track all the existing divergences but the new ones will be added here as we discover them.

## Runtimes

The tables compare [JVM Clojure 1.12.8](https://github.com/clojure/clojure/tree/clojure-1.12.8), [ClojureCLR 1.12.6](https://github.com/clojure/clojure-clr/tree/clojure-1.12.6) and [MAGIC on `develop`](https://github.com/flybot-sg/magic/tree/develop), after 0.14.0. MAGIC implements Clojure 1.10's `clojure.core`, plus the functions Clojure 1.11 added. It ports bug fixes from later Clojure and ClojureCLR releases, but not their other features.

MAGIC runs on Mono and IL2CPP. It gives the same result on both. 

ClojureCLR runs on Mono and .NET. A ClojureCLR cell names the runtime when the two give different results.

## Decided

### `abs`

**Rule 1**: follow the docstring.

**Since**: `develop` after 0.14.0, in [`138d9430`](https://github.com/flybot-sg/magic/commit/138d94306f11edff7a09be515b2012490e58565d).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(abs -9223372036854775808)` | `-9223372036854775808` | `-9223372036854775808` | throws `OverflowException` |

The docstring says that `abs` returns `Long/MIN_VALUE` unchanged. ClojureCLR calls `Math.Abs`, which throws on that value.

### `num`

**Rule 2**: match JVM Clojure.

**Since**: `develop` after 0.14.0, in [`a6861a9a`](https://github.com/flybot-sg/magic/commit/a6861a9a9c74fee3f7f4cf860399eb2599303382).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(num nil)` | `nil` | `nil` | throws `InvalidCastException` |

On the JVM, `num` casts its argument to `Number`. The cast lets `nil` through. ClojureCLR first checks that the argument is a number, so it throws on `nil`.

### `quot`, `rem` and `mod` on BigDecimal

**Rule 2**: match JVM Clojure.

**Since**: `develop` after 0.14.0, in [`db2351f5`](https://github.com/flybot-sg/magic/commit/db2351f58dd533e675c934640bbf5ccc4e0875a1).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(quot 10.0M 3)` | `3.0M` | `3.0M` | `3M` |
| `(quot 100M 5.0M)` | `2E+1M` | `2E+1M` | `20M` |
| `(rem 100M 5.0M)`, `(mod 100M 5.0M)` | `0M` | `0M` | `0.0M` |

Java's quotient takes the dividend's scale minus the divisor's scale, when it can. ClojureCLR's `BigDecimal.DivideInteger` always gives it scale 0, as the General Decimal Arithmetic spec does. `rem` and `mod` subtract the quotient times the divisor, so the quotient's scale changes their scale too. `=` ignores the scale, but `str` and `pr` show it.

### Casting NaN to an integer

**Rule 2**: match JVM Clojure. The unsigned casts, which the JVM does not have, follow the signed cast of the same width.

**Since**: `develop` after 0.14.0, in [`e259265a`](https://github.com/flybot-sg/magic/commit/e259265ab242249c0ccef86230c4f0b1a0a6d077).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `((fn [^double x] (int x)) ##NaN)` | `0` | `0` | `-2147483648` on Mono and .NET 8 on x64, `0` on arm64 and on .NET 10 |
| `((fn [^double x] (byte x)) ##NaN)` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` on Mono and .NET 8 on x64, `0` on arm64 and on .NET 10 |
| `(ulong (identity ##NaN))` | no `ulong` | `0` | throws `OverflowException` |

Java converts NaN to `0`. The JVM's `int` and `long` casts let NaN through to that conversion; its `byte`, `short` and `char` casts reject it. ClojureCLR lets NaN through to a C# cast in all but `char`. ECMA-335 leaves that cast's result unspecified, so Mono and .NET 8 return what the CPU gives: the type's minimum on x64, `0` on arm64. .NET 9 and later give `0`. MAGIC follows the JVM on every CPU. Its boxed casts, `ulong` included, truncate and check the range as the JVM's `longCast` does.

### `parse-long`

**Rule 1**: follow the docstring. Trailing NULs and non-ASCII digits fall to rule 3.

**Since**: `develop` after 0.14.0, in [`9fe8371f`](https://github.com/flybot-sg/magic/commit/9fe8371f1a2dd8d11ee4e789078cf31574dea23d).

| Input | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `" 42"`, `"42 "`, `"42\r"` | `nil` | `nil` | `42` |
| `"42\u0000"` | `nil` | `42` | `42` |
| `"١٢٣"`, `"１２"` | `123`, `12` | `nil` | `nil` |

The docstring allows digits with an optional sign. ClojureCLR calls `Int64.Parse`, which also skips whitespace around the number. MAGIC calls `Int64.TryParse` with `NumberStyles.AllowLeadingSign`, which rejects that whitespace.

`Int64.TryParse` still skips trailing NUL characters, and it reads ASCII digits only. Fixing those two cases would mean writing a parser, so MAGIC does not.

### `parse-double`

**Rule 1**: follow the docstring. Hex floats and `-0.0` fall to rule 3.

**Since**: `develop` after 0.14.0, in [`9fe8371f`](https://github.com/flybot-sg/magic/commit/9fe8371f1a2dd8d11ee4e789078cf31574dea23d).

| Input | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `"1,000"`, `"1,5"` | `nil` | `nil` | `1000.0`, `15.0` |
| `"1.0d"`, `"1.5F"` | `1.0`, `1.5` | `1.0`, `1.5` | `nil` |
| `"\u00011.5"` | `1.5` | `1.5` | `nil` |
| `"1e400"`, `"-1e400"` | `##Inf`, `##-Inf` | `##Inf`, `##-Inf` | `nil` on Mono, `##Inf` and `##-Inf` on .NET |
| `"+NaN"`, `"+Infinity"` | `##NaN`, `##Inf` | `##NaN`, `##Inf` | `nil` on Mono, `##NaN` and `##Inf` on .NET |
| `"nan"`, `"infinity"` | `nil` | `nil` | `nil` on Mono, `##NaN` and `##Inf` on .NET |
| `"0x1.8p1"` | `3.0` | `nil` | `nil` |
| `"-0.0"`, `"-0"` | `-0.0` | `0.0` on Mono and IL2CPP, `-0.0` on .NET 10 | `0.0` on Mono, `-0.0` on .NET |

The docstring links the grammar of Java's `Double.valueOf`. MAGIC checks the string against that grammar with a regex, then calls `Double.TryParse`. ClojureCLR calls `Double.Parse` directly, so its result depends on the .NET runtime.

MAGIC's grammar leaves out hex floats, which are rare. On Mono and IL2CPP, `Double.TryParse` drops the sign of `-0.0`. `(= -0.0 0.0)` is true, so MAGIC accepts that difference.

### `parse-uuid`

**Rule 1**: follow the docstring.

**Since**: `develop` after 0.14.0, in [`9fe8371f`](https://github.com/flybot-sg/magic/commit/9fe8371f1a2dd8d11ee4e789078cf31574dea23d).

In this table, `U` stands for `6ba7b810-9dad-11d1-80b4-00c04fd430c8`.

| Input | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `"6ba7b8109dad11d180b400c04fd430c8"` | `nil` | `nil` | `#uuid "U"` |
| `"{U}"`, `"(U)"` | `nil` | `nil` | `#uuid "U"` |
| `" U "`, `"U\n"` | `nil` | `nil` | `#uuid "U"` |
| `"1-1-1-1-1"` | `#uuid "00000001-0001-0001-0001-000000000001"` | `nil` | `nil` |
| `"6ba7b810-+dad-11d1-80b4-00c04fd430c8"` | `#uuid "6ba7b810-0dad-11d1-80b4-00c04fd430c8"` | `nil` | `#uuid "6ba7b810-0dad-11d1-80b4-00c04fd430c8"` |
| `"6ba7b810-9dad-11d1-80b4-00c04fd43０c8"`, with a fullwidth `０` | `#uuid "U"` | `nil` | `nil` |

The docstring links the grammar of `UUID.toString`. It has 5 groups of 8, 4, 4, 4 and 12 hex digits. The docstring does not say what happens to a string outside that grammar. MAGIC returns `nil` for it, as ClojureScript does. Both check the string against the grammar with a regex.

ClojureCLR calls `Guid.Parse`. It also accepts other GUID formats, whitespace around them and a sign inside a group. MAGIC does not call `Guid.TryParseExact` with the `"D"` format instead, because it still accepts a sign or `0x` inside a group, on Mono and on .NET.

The JVM calls `UUID.fromString`. It also accepts shorter groups, a sign inside a group and non-ASCII digits. So on the last three rows, MAGIC differs from the JVM.

### `re-matches` and `re-find`

**Rule 1** for `re-matches`, whose docstring names `Matcher.matches()`. **Rule 2** for unmatched groups. Named groups fall to rule 3.

**Since**: `develop` after 0.14.0, in [`2aad5e88`](https://github.com/flybot-sg/magic/commit/2aad5e8828b79cfc053f0a0a20f9bbc48e3388f7), [`11872437`](https://github.com/flybot-sg/magic/commit/11872437cbb6597994e4b7da4f9c130c106c4e8d) and [`70f51921`](https://github.com/flybot-sg/magic/commit/70f519216fad15a508dc4b89b706459ecc9cc2ab).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(re-matches #"a" "a\n")` | `nil` | `nil` | `"a"` |
| `(re-matches #"a\|ab" "ab")` | `"ab"` | `"ab"` | `"a"` |
| `(re-matches #"a\|b" "ab")` | `nil` | `nil` | `"a"` |
| `(re-matches #"(?m)a$" "a\n")` | `nil` | `nil` | `"a"` |
| `(re-matches #"(?x)a # c" "a\n")` | `nil` | `nil` | `"a"` |
| `(re-find #"(a)?b" "b")` | `["b" nil]` | `["b" nil]` | `["b" ""]` |
| `(clojure.string/replace "ab" #"(a)\|(b)" #(if (second %) "A" "B"))` | `"AB"` | `"AB"` | `"AA"` |
| `(re-find #"(?<y>\d+)-(\d+)" "12-34")` | `["12-34" "12" "34"]` | `["12-34" "34" "12"]` | `["12-34" "34" "12"]` |

`re-matches` must match the whole string, as Java's `Matcher.matches` does. ClojureCLR adds `^` and `$` around the pattern. In .NET, `$` also matches before a final newline. An alternation also splits the anchors: `^a|ab$` reads as `^a` or `ab$`. In multiline mode, `$` matches before any newline. In `(?x)` mode, the added `$` falls inside a `#` comment. MAGIC wraps the pattern in `\A(?:` and `)\z` instead.

On the JVM and in MAGIC, an unmatched group is `nil`. ClojureCLR returns `""`. `""` is truthy, so a test on the group does not take the same branch as on the JVM, as in the `replace` row.

.NET numbers the named groups after the unnamed ones. MAGIC does not renumber them, because that would mean parsing the pattern. In portable code, do not mix named and unnamed groups.

### `compare` on strings, symbols and keywords

**Rule 1**: follow the docstring.

**Since**: 0.12.0, in [`261f531d`](https://github.com/flybot-sg/magic/commit/261f531d26c6ff24bab9539122734b23af4cd2dc).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(compare "a" "B")`, `(compare 'a 'B)`, `(compare :a :B)` | `31` | `31` | `-1` |
| `(compare "a-b" "ab")` | `-53` | `-53` | `-1` on .NET, `1` on Mono |
| `(sort ["a" "B" "b" "A"])` | `("A" "B" "a" "b")` | `("A" "B" "a" "b")` | `("a" "A" "b" "B")` |
| `(sort ["ä" "b" "a" "z"])` | `("a" "b" "z" "ä")` | `("a" "b" "z" "ä")` | `("a" "ä" "b" "z")` |

The docstring says that `compare` is the same as Java's `compareTo`. Java compares strings by UTF-16 code unit. ClojureCLR calls `String.CompareTo`, which follows the collation of the machine's culture. MAGIC calls `String.CompareOrdinal`, which compares code units. Symbols and keywords compare their namespace and name the same way. The ClojureCLR results come from the `en-SG` culture.

### `hash` on strings and maps

**Rule 2**: match JVM Clojure.

**Since**: 0.1.0, in [`bc629a67`](https://github.com/flybot-sg/magic/commit/bc629a6702001240352f2fd808736a198ca19290).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(hash "abc")` | `74834163` | `74834163` | `1118836419` |
| `(hash {"a" 1})` | `-206765979` | `-206765979` | `1521080224` |
| `(seq #{"a" "b" "c"})` | `("a" "b" "c")` | `("a" "b" "c")` | `("c" "b" "a")` |

The JVM hashes a string with Murmur3 over Java's `String.hashCode`. ClojureCLR runs Murmur3 over the characters of the string. MAGIC computes Java's `String.hashCode` first, as the JVM does. So a hash set or hash map of strings iterates in the JVM's order. A record's hash also matches the JVM's.

### `sort` and `sort-by`

**Rule 1** for stability, which the docstring promises. **Rule 2** for a comparator that returns a boolean.

**Since**: 0.1.0, in [`52020c30`](https://github.com/flybot-sg/magic/commit/52020c3019329370b6f22ccdf0b9b0bf657c21b2) for the boolean comparator and [`296709fd`](https://github.com/flybot-sg/magic/commit/296709fd2d9cda818ce50ffb268a6ebfc91652fe) for stability.

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(take 3 (sort-by (constantly 0) (range 20)))` | `(0 1 2)` | `(0 1 2)` | `(0 17 16)` |
| `(sort > [1 3 2 4])` | `(4 3 2 1)` | `(4 3 2 1)` | `(1 3 2 4)` |

ClojureCLR sorts with `Array.Sort`, which is not stable. MAGIC sorts with `Enumerable.OrderBy`, which is stable. On the JVM, a fn used as a comparator reads `true` as "less than". ClojureCLR converts `true` to 1 and `false` to 0, so a predicate never returns "less than". MAGIC reads a boolean as the JVM does.

### `clojure.string/split`

**Rule 2**: match JVM Clojure.

**Since**: 0.13.0, in [`a18e9d7a`](https://github.com/flybot-sg/magic/commit/a18e9d7ae1554c0d2849983cef8df19ec456b894).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(clojure.string/split "abc" #"")` | `["a" "b" "c"]` | `["a" "b" "c"]` | `["" "a" "b" "c"]` |
| `(clojure.string/split "aXbXc" #"X*")` | `["a" "" "b" "" "c"]` | `["a" "" "b" "" "c"]` | `["" "a" "" "b" "" "c"]` |

When the pattern matches an empty string at the start, Java's `Pattern.split` drops the empty first part. .NET's `Regex.Split` returns it. MAGIC drops it after the split.

### `spit`

**Rule 2**: match JVM Clojure.

**Since**: 0.13.0, in [`3f41c77c`](https://github.com/flybot-sg/magic/commit/3f41c77c9faf71c5efd361d50dc10c606c08ab88).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(spit f "AB")` on a file that holds `"DATA-PRESENT"`, then `(slurp f)` | `"AB"` | `"AB"` | `"ABTA-PRESENT"` |
| `(spit f "CD" :append true)` on a file that holds `"AB"`, then `(slurp f)` | `"ABCD"` | `"ABCD"` | `"CD"` |

ClojureCLR opens the file with `FileMode.OpenOrCreate`, and does not read `:append`. So `spit` writes from the start of the file. It does not truncate the file. MAGIC opens the file with `FileMode.Create`, or with `FileMode.Append` when `:append` is true.

### `pr` on doubles

**Rule 1**: follow the docstring.

**Since**: 0.12.0, in [`ce253e01`](https://github.com/flybot-sg/magic/commit/ce253e013e6003e4caa23f2989562425bf77050d).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(pr-str (+ 0.1 0.2))` | `"0.30000000000000004"` | `"0.30000000000000004"` | `"0.3"` on Mono, `"0.30000000000000004"` on .NET |
| `(pr-str (/ 2.0 3))` | `"0.6666666666666666"` | `"0.66666666666666663"` on Mono and IL2CPP, `"0.6666666666666666"` on .NET 10 | `"0.666666666666667"` on Mono, `"0.6666666666666666"` on .NET |

The docstring says that `pr` prints objects in a way the reader can read. ClojureCLR prints a double with `ToString()`. On Mono, `ToString()` gives 15 significant digits, so the reader returns a different double. MAGIC prints with the `"R"` format, which reads back as the same double. On Mono and IL2CPP, `"R"` sometimes prints 17 digits where the JVM prints 16.

### `#object` printing

**Rule 2**: match JVM Clojure.

**Since**: 0.13.0, in [`88b40789`](https://github.com/flybot-sg/magic/commit/88b40789b50454ac7f4c2979bbdb4a836e185588).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(pr (Object.))` | `#object[java.lang.Object 0x… "java.lang.Object@…"]` | `#object[System.Object 0x… "System.Object"]` | `#object[Object 0x… "System.Object"]` |

The JVM writes `Class.getName`, which includes the package. ClojureCLR writes `Type.Name`, which drops the namespace. A short name does not identify a type: `Random` can be `System.Random` or any other type named `Random`.

ClojureCLR prints a type itself with `Type.FullName`. So `(pr System.Random)` prints `System.Random`, and `(pr (System.Random. 1))` prints `#object[Random 0x… …]`. MAGIC writes `Type.FullName` for both. `Type.FullName` is the CLR's equivalent of `Class.getName`.

### Reading a double that is out of range

**Rule 2**: match JVM Clojure.

**Since**: 0.12.0, in [`2a11d63b`](https://github.com/flybot-sg/magic/commit/2a11d63b73b108299bb1add6a1b442265f11cd94).

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(read-string "1e400")` | `##Inf` | `##Inf` | throws `OverflowException` on Mono, `##Inf` on .NET |
| `(clojure.edn/read-string "-1e400")` | `##-Inf` | `##-Inf` | throws `OverflowException` on Mono, `##-Inf` on .NET |

The Clojure reader and the EDN reader call `Double.Parse`. On Mono, `Double.Parse` throws on a number out of range. On .NET, it returns an infinity, as Java does. MAGIC catches the `OverflowException`, and returns the infinity with the number's sign.

### Source file of a namespace

**Rule 3**: follow ClojureCLR.

**Since**: 0.12.0, in [`e1ae8481`](https://github.com/flybot-sg/magic/commit/e1ae8481a7dd932ac1d9f23bc1451249f5bb0be4) for `.cljr` and [`fd027ffd`](https://github.com/flybot-sg/magic/commit/fd027ffde523ca8ee9b9bf65b4f21058097f5b81) for `.cljc` before `.clj`.

| Source files of namespace `a` | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `a.clj`, `a.cljc` | `a.clj` | `a.cljc` | `a.cljc` |
| `a.clj`, `a.cljc`, `a.cljr` | `a.clj` | `a.cljr` | `a.cljr` |

The cells name the file that `require` loads. `require` and `nos build` look for `.cljr`, then `.cljc`, then `.clj`, as ClojureCLR does. The JVM looks for `.clj`, then `.cljc`. In a library with both files, the `.clj` file is usually for the JVM only. With the JVM's order, MAGIC would load code that it cannot run.

### `set!` on a member

**Rule 2** for the conversion on an untyped target: match JVM Clojure. **Rule 4** for a missing member.

**Since**: `develop` after 0.14.0, in [`ed2e51ad`](https://github.com/flybot-sg/magic/commit/ed2e51adc48187420aa631603756bd58cf7b31e4) for the conversion and [`e3c6966f`](https://github.com/flybot-sg/magic/commit/e3c6966fe7bcf0395e3aaeb33abb0cbc65bd4741) for the missing member.

In the first row, `x` is untyped and `n` is an `int` member: `java.awt.Point`'s `x` on the JVM, `CspParameters`'s `KeyNumber` on the CLR.

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(set! (.n x) 99)` | stores `99` | stores `99` | throws `ArgumentException` |
| `(fn [^String s] (set! (.nope s) 1))` | compiles, throws when called | compile error | compiles, throws when called |

`99` is a `long`, so storing it in an `int` member needs a narrowing conversion. The JVM and MAGIC convert it. ClojureCLR 1.12.6 passes it to .NET reflection, which does not narrow.

When the target's type is known, MAGIC looks the member up at compile time and reports a missing one there, for a read as well as for `set!`. The JVM and ClojureCLR fall back to reflection at run time.

## Not decided yet

MAGIC got these behaviors from ClojureCLR when Ramsey Nasser forked it.

- The runtime comes from [Arcadia](https://github.com/arcadia-unity/Arcadia)'s fork of ClojureCLR, which Ramsey Nasser started in 2014. That fork last merged ClojureCLR on 5 September 2018, in [`f97e0e5f`](https://github.com/flybot-sg/magic/commit/f97e0e5faed77a494708546f42ed512cbb36f8d2). It took ClojureCLR's master of 28 May 2018, just after the 1.9.0 release.
- The stdlib is ClojureCLR's 1.9.0 stdlib. Ramsey Nasser copied it into MAGIC on 20 May 2020, in [`6b962506`](https://github.com/flybot-sg/magic/commit/6b9625063888bfa5eeb103c9a93fb8894f01006e).

### `rationalize`, `bigdec`, `bigint` and `biginteger` on a double

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(rationalize 0.1)` | `1/10` | `3602879701896397/36028797018963968` | `3602879701896397/36028797018963968` |
| `(bigdec 0.1)` | `0.1M` | `0.1000000000000000055511151231257827…M` | `0.1000000000000000055511151231257827…M` |
| `(bigint 1e23)` | `100000000000000000000000N` | `99999999999999991611392N` | `99999999999999991611392N` |
| `(biginteger 1e23)` | `100000000000000000000000` | `99999999999999991611392` | `99999999999999991611392` |
| `(rationalize 5e-324)` | `49/10^325` | `1/2^1074` | about `1.11E-308` |

The JVM reads a double through `BigDecimal.valueOf`, which uses its shortest decimal string. ClojureCLR and MAGIC read the exact binary value of the double, as Java's `new BigDecimal(double)` does. Matching the JVM would mean writing a shortest-decimal algorithm, because on Mono and IL2CPP the `"R"` format does not always give the shortest string.

**Rule 4** for subnormal doubles: ClojureCLR reads a subnormal double, below about `2.2E-308`, as a much larger value. MAGIC reads its exact value.

### Reusing a matcher after `.matches`

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(let [m (re-matcher #"a" "aa")] [(.matches m) (re-find m)])` | `[false "a"]` | `[false nil]` | `[false nil]` |

`.matches` replaces the matcher's pattern with an anchored one. A later `re-find` on the same matcher uses that anchored pattern, and finds nothing.

### Formatting doubles in `str` and `pr`

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(str 1.0)` | `"1.0"` | `"1"` | `"1"` |
| `(str (+ 0.1 0.2))` | `"0.30000000000000004"` | `"0.3"` on Mono and IL2CPP, `"0.30000000000000004"` on .NET 10 | `"0.3"` on Mono, `"0.30000000000000004"` on .NET |
| `(str -0.0)` | `"-0.0"` | `"0"` on Mono and IL2CPP, `"-0"` on .NET 10 | `"0"` on Mono, `"-0"` on .NET |
| `(pr-str 1e7)` | `"1.0E7"` | `"10000000.0"` | `"10000000.0"` |
| `(pr-str 1e21)`, `(pr-str 1e-5)` | `"1.0E21"`, `"1.0E-5"` | `"1E+21"`, `"1E-05"` | `"1E+21"`, `"1E-05"` |

`str` returns the .NET `ToString()` of the double. Java's `Double.toString` always writes a decimal point. It switches to `E` notation below 10^-3 and from 10^7. `pr` adds `.0` to a whole number, but uses the .NET exponent format. The reader reads each of these `pr` results back as the same double.

### `clojure.string/starts-with?` and `ends-with?`

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(clojure.string/starts-with? "\u00adab" "ab")` | `false` | `false` on Mono and IL2CPP, `true` on .NET 10 | `false` on Mono, `true` on .NET |
| `(clojure.string/ends-with? "ab\u00ad" "ab")` | `false` | `false` on Mono and IL2CPP, `true` on .NET 10 | `false` on Mono, `true` on .NET |

`\u00ad` is a soft hyphen. ClojureCLR and MAGIC call `String.StartsWith` and `String.EndsWith`, which compare with the culture. On .NET, that comparison ignores a soft hyphen. On Mono, it does not. Java compares the characters.

### Chars in arithmetic

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(+ \a 1)` | throws `ClassCastException` | `98` | `98` |
| `(== \a 97)` | throws `ClassCastException` | `true` | `true` |

On the JVM, a `Character` is not a `Number`. ClojureCLR and MAGIC use the UTF-16 code of a `Char` in arithmetic.

### Unsigned types

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(byte -1)` | `-1` | throws `ArgumentException` | throws `ArgumentException` |
| `(byte 200)` | throws `IllegalArgumentException` | `200` | `200` |
| `(vec (byte-array [-1 200]))` | `[-1 -56]` | `[255 200]` | `[255 200]` |
| `((fn [^double x] (byte x)) -0.5)` | `0` | throws `ArgumentException` | `0` |
| `((fn [^double x] (uint x)) -0.5)`, `((fn [^double x] (ulong x)) -0.5)` | no `uint` or `ulong` | throws `ArgumentException` | `0` |

On the JVM, a byte is signed, from -128 to 127. ClojureCLR and MAGIC map `byte` and `byte-array` to `System.Byte`, which is unsigned, from 0 to 255, so a `byte[]` passes as is to .NET APIs such as streams and encodings. `sbyte` is the signed one. `byte-array` wraps a value out of range on both.

MAGIC checks a primitive double against an unsigned type's range before truncating it, as the JVM does for `char`, its only unsigned type. So `-0.5` throws for `byte`, `ushort`, `uint` and `ulong`, but `(byte (identity -0.5))` gives `0`. ClojureCLR has no cast from a double to these types: it boxes the double, then truncates it.

### Which members `set!` writes, and how it rounds

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(set! (.n x) 1.5)`, with an untyped `x` and an `int` member `n` | stores `1` | stores `2` | throws `ArgumentException` |
| `(set! (.-a x) 2)` outside the `deftype`, on its `^:unsynchronized-mutable` field `a` | throws `IllegalArgumentException` | writes the field | writes the field |
| `(set! (. this a) 2)` in a `deftype` with a mutable field `a` and an interface method `a` | compile error | writes the field | writes the field |

On an untyped target, MAGIC converts with `Convert.ChangeType`, which rounds half to even. The JVM truncates, and so does MAGIC when the target's type is known.

The JVM makes a mutable `deftype` field private, so only the type's own methods can write it. ClojureCLR and MAGIC make it public.

For `(. this a)`, the JVM looks for a method before a field, and a method cannot be assigned. ClojureCLR and MAGIC pick the field.

### Exception from a narrowing cast

| Form | JVM | MAGIC | ClojureCLR |
|---|---|---|---|
| `(int 3000000000)` | throws `ArithmeticException` | throws `ArgumentException` | throws `ArgumentException` |

`(catch ArithmeticException e ...)` catches this on the JVM only. On the CLR, `ArgumentException` does not extend `System.ArithmeticException`.
