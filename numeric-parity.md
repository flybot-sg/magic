# Numeric parity: casts to an integer

How JVM Clojure, MAGIC and ClojureCLR convert a number to an integer type, form by form.
The results below come from one run on 2026-12-18; rerun them with [How to run](#how-to-run).

## Runtimes

| Column | Runtime | Run with |
|---|---|---|
| JVM | Clojure 1.12.8 on Java 21, arm64 | `clojure -M probe.clj` |
| MAGIC, this branch | `fix/nan-integer-cast` with its `ulongCast` and `decimal` fixes, on Mono 6.14 arm64 and Mono 6.12 x64 | `nos -e '(load-file ...)'`, from `bb build-runtime`'s `nostrand/bin` |
| MAGIC `develop` | the same `nos`, with `develop`'s `Clojure.dll` | as above, from a copy of `nostrand/bin` |
| ClojureCLR | 1.12.6 on Mono 6.14 arm64, Mono 6.12 x64, .NET 8 x64, .NET 10 arm64 and .NET 10 x64 | a small C# host on Mono; `Clojure.Main` on .NET |

A cell names the platforms when they give different results.
"n/a" means the runtime has no such function, such as `ulong` or `decimal` on the JVM.

No REPL or prepl was involved.
Each runtime loads `probe.clj` once, as a script or with `load-file`, and the probe `eval`s each form inside a `try`.

## Findings

- On this branch, MAGIC casts NaN as the JVM does, on both CPUs, and a boxed `ulong` cast truncates and checks the range.
- MAGIC still depends on the CPU for unchecked casts, the top of an integer's range, and most rows under [Other conversions to an integer](#other-conversions-to-an-integer).
- MAGIC converts a CLR `decimal` exactly. A `BigDecimal` goes through a double, as on the JVM, so `(short (identity 32767.999999999999999M))` throws on both, where `develop` and ClojureCLR give `32767`.
- `byte` is unsigned on the CLR, so `(byte (identity -1.5))` throws where the JVM gives `-1`; the JVM's `byte` is the CLR's `sbyte`.
- A primitive double in `(-1, 0)` cast to an unsigned type throws in MAGIC, as the JVM's `char` does, but gives `0` when boxed, and `0` in ClojureCLR.
- ClojureCLR gives `0` for NaN on arm64 and on .NET 10; x64 before .NET 9 returns what the CPU gives.

## How to run

### Set up the runtimes

All of this ran on an arm64 Mac.

- **JVM**: the Clojure CLI. `run-all.sh` pins Clojure 1.12.8 with `-Sdeps`.
- **MAGIC, this branch**: `bb build-runtime` in the MAGIC checkout, which builds `nostrand/bin/Release/net48/NostrandMain.exe`.
- **MAGIC `develop`**: copy `nostrand/bin/Release/net48` to a folder of its own, then replace its `Clojure.dll` with `develop`'s and delete its `Clojure.pdb`:
  `git show develop:magic-unity/Runtime/magic/Clojure.dll > <copy>/Clojure.dll`.
  Unity's `Clojure.dll` is the same `net48` build as nostrand's.
- **x64 Mono**: macOS Rosetta runs Mono 6.12 from the official installer, `arch -x86_64 /Library/Frameworks/Mono.framework/Versions/Current/bin/mono`.
  Homebrew's `mono` is arm64 only, and the amd64 `mono` Docker image aborts under Docker's Rosetta.
- **ClojureCLR on Mono**: there is no Mono build of `Clojure.Main`, so a host loads the NuGet package.
  Download these `.nupkg` files from nuget.org and unzip them, then copy the DLLs into one folder:
  - `Clojure` 1.12.6, `lib/net462`
  - `DynamicLanguageRuntime` 1.3.5 and `Microsoft.Extensions.DependencyModel` 10.0.11, `lib/net462`
  - `clojure.spec.alpha` 0.6.250, `clojure.core.specs.alpha` 0.5.82 and `clojure.tools.reader` 1.5.2, `lib/netstandard2.0`

  In that folder, save this as `Host.cs` and compile it with `mcs Host.cs -r:Clojure.dll`:

  ```csharp
  using System;
  using clojure.lang;
  static class Host {
    static void Main(string[] args) {
      RT.Init();
      var loadString = RT.var("clojure.core", "load-string");
      Console.WriteLine(loadString.invoke(args[0]));
    }
  }
  ```
- **ClojureCLR on .NET 10 arm64**: `dotnet tool install -g Clojure.Main --version 1.12.6`.
  The tool runs on the newest runtime installed, so `run-all.sh` starts its `net10.0` build with `dotnet` directly.
- **ClojureCLR on x64 .NET**: Docker with `--platform linux/amd64` and the `mcr.microsoft.com/dotnet/sdk:8.0` and `sdk:10.0` images.
  `run-all.sh` installs `Clojure.Main` in the container on each run.

### Run

Save `probe.clj`, `run-all.sh` and `merge.clj` from below into one folder, then:

```sh
MAGIC=~/gh-repos/magic CLR_MONO=<folder with Host.exe> NOS_DEVELOP=<copy of nostrand/bin> ./run-all.sh
bb merge.clj > tables.md
```

`run-all.sh` writes one `.tsv` per runtime.
`merge.clj` checks that every runtime ran the same forms, then writes the tables in [Results](#results).
To probe a single runtime, run only its line of `run-all.sh`.

`probe.clj`:

```clojure
;; Prints one line per form: section, form and result, separated by tabs.
;; Portable: runs unchanged on JVM Clojure, ClojureCLR and MAGIC.
(require 'clojure.string)

(def targets '[byte sbyte short ushort int uint long ulong char])

(def sections
  [["Primitive NaN"
    (concat (for [t targets] (str "((fn [^double x] (" t " x)) ##NaN)"))
            (for [t targets] (str "(let [x (float ##NaN)] (" t " x))")))]
   ["Boxed NaN"
    (for [v ["##NaN" "(float ##NaN)"] t targets]
      (str "(" t " (identity " v "))"))]
   ["Infinity"
    (concat (for [t targets] (str "((fn [^double x] (" t " x)) ##Inf)"))
            (for [t targets] (str "(" t " (identity ##-Inf))")))]
   ["Boxed fractions"
    (for [v ["2.7" "-0.5" "-1.5" "(float 2.7)" "7/2" "-3/2" "3.5M" "(decimal 3.5)"]
          t '[byte int long ulong char]]
      (str "(" t " (identity " v "))"))]
   ["Primitive fractions"
    (for [t '[byte int uint ulong char]]
      (str "((fn [^double x] (" t " x)) -0.5)"))]
   ["Boxed ulong range"
    (concat
     (for [v ["18446744073709551615N" "(biginteger 18446744073709551615)"
              "36893488147419103231/2" "18446744073709551615.9M" "1e19"
              "-1" "-1N" "(biginteger -1)" "-1.5M" "(decimal -1.5)"
              "18446744073709551616N" "(decimal 1e20)"]]
       (str "(ulong (identity " v "))"))
     (for [t '[sbyte short ushort long]]
       (str "(" t " (identity (ulong 18446744073709551615)))")))]
   ["Precision"
    ["(byte (identity (Decimal/Parse \"255.99999999999999999\")))"
     "(uint (identity (Decimal/Parse \"4294967295.99999999\")))"
     "(long (identity (Decimal/Parse \"9007199254740993\")))"
     "(ulong (identity (Decimal/Parse \"9007199254740993\")))"
     "(long (identity (Decimal/Parse \"9223372036854775808\")))"
     "(short (identity 32767.999999999999999M))"
     "(int (identity 2147483647.99999999999M))"
     "(long (identity 9007199254740993M))"
     "(ulong (identity 9007199254740993M))"
     "(long (identity 9007199254740993N))"
     "(long (identity 18014398509481987/2))"]]
   ["Top of the range"
    ["(let [x (float 2147483648)] (int x))"
     "(let [x (float 4294967296)] (uint x))"
     "((fn [^double x] (long x)) 9.223372036854775807E18)"
     "(let [x (float 9.223372036854775807E18)] (long x))"
     "((fn [^double x] (ulong x)) 1.8446744073709552E19)"]]
   ["Unchecked casts"
    (concat
     (for [t '[byte short int long char]]
       (str "(unchecked-" t " (identity ##NaN))"))
     (for [t '[int long]]
       (str "((fn [^double x] (unchecked-" t " x)) ##NaN)"))
     ["(unchecked-int 1e20)" "(unchecked-int -1e20)" "(unchecked-long 1e20)"
      "((fn [^double x] (unchecked-int x)) 1e20)"
      "(binding [*unchecked-math* true] (eval '((fn [^double x] (int x)) 1e20)))"])]
   ["Other conversions to an integer"
    ["(vec (int-array [##NaN]))" "(vec (long-array [##NaN]))"
     "(vec (short-array [##NaN]))" "(vec (byte-array [##NaN]))"
     "(vec (int-array 2 ##NaN))" "(vec (int-array [2.7 -2.7]))"
     "(vec (int-array [1e20]))"
     "(get \"abc\" ##NaN)" "(get \"abc\" 1.9)" "(get (int-array [7 8]) ##NaN)"
     "(contains? \"abc\" ##NaN)" "(count (object-array ##NaN))"
     "(nth [7 8] ##NaN)" "(nth \"ab\" 1.9)" "(aget (int-array [7 8]) ##NaN)"
     "(sort (fn [a b] ##NaN) [3 1 2])"]]])

(defn short-name [x]
  (last (clojure.string/split (str (class x)) #"[. $+]")))

(defn root [e]
  (let [c (ex-cause e)]
    (if (and c (#{"CompilerException" "ExceptionInfo"} (short-name e)))
      (root c)
      e)))

(defn show [v]
  (cond (char? v) (str "(char " (int v) ")")
        (nil? v) "nil"
        :else (pr-str v)))

(defn run [form]
  (try (show (eval (read-string form)))
       (catch Exception e
         (let [e (root e)]
           (if (re-find #"Unable to resolve symbol|No such namespace|No matching|Unable to find"
                        (str (ex-message e)))
             "n/a"
             (str "throws " (short-name e)))))))

(println (str "runtime\t" (clojure-version) "\t"
              (try (eval (read-string "(str System.Runtime.InteropServices.RuntimeInformation/FrameworkDescription \" \" System.Runtime.InteropServices.RuntimeInformation/ProcessArchitecture)"))
                   (catch Exception _
                     (eval (read-string "(str \"Java \" (System/getProperty \"java.version\") \" \" (System/getProperty \"os.arch\"))"))))))

(doseq [[section forms] sections
        form forms]
  (println (str section "\t" form "\t" (run form))))
```

`run-all.sh`:

```sh
#!/bin/sh
# Runs probe.clj on every runtime, writing <runtime>.tsv next to it.
# MAGIC=<magic checkout>, CLR_MONO=<folder holding Host.exe>, NOS_DEVELOP=<nostrand bin with develop's Clojure.dll>
set -e
P=$(cd "$(dirname "$0")" && pwd)
MONO_X64="arch -x86_64 /Library/Frameworks/Mono.framework/Versions/Current/bin/mono"
CLR_NET=~/.dotnet/tools/.store/clojure.main/1.12.6/clojure.main/1.12.6/tools/net10.0/any/Clojure.Main.dll
LOAD="(load-file \"$P/probe.clj\")"

cd "$P"
clojure -Sdeps '{:deps {org.clojure/clojure {:mvn/version "1.12.8"}}}' -M probe.clj > jvm.tsv

cd "$MAGIC/magic-compiler"
mono ../nostrand/bin/Release/net48/NostrandMain.exe -e "$LOAD" > "$P/magic-arm64.tsv"
$MONO_X64 ../nostrand/bin/Release/net48/NostrandMain.exe -e "$LOAD" > "$P/magic-x64.tsv"
mono "$NOS_DEVELOP/NostrandMain.exe" -e "$LOAD" > "$P/develop-arm64.tsv"
$MONO_X64 "$NOS_DEVELOP/NostrandMain.exe" -e "$LOAD" > "$P/develop-x64.tsv"

cd "$CLR_MONO"
mono Host.exe "$LOAD" | grep "$(printf '\t')" > "$P/clr-mono-arm64.tsv"
$MONO_X64 Host.exe "$LOAD" | grep "$(printf '\t')" > "$P/clr-mono-x64.tsv"

cd "$P"
dotnet "$CLR_NET" probe.clj > clr-net10-arm64.tsv
for v in 8 10; do
  docker run --rm --platform linux/amd64 -v "$P":/work -w /work mcr.microsoft.com/dotnet/sdk:$v.0 \
    sh -c 'dotnet tool install -g Clojure.Main --version 1.12.6 > /dev/null && ~/.dotnet/tools/Clojure.Main probe.clj' \
    > clr-net$v-x64.tsv
done
```

`merge.clj`:

```clojure
;; bb merge.clj: merges the probe's .tsv outputs into one Markdown table per section.
(require '[clojure.string :as str])

(def columns
  [["JVM" [["jvm" nil]]]
   ["MAGIC, this branch" [["magic-arm64" "arm64"] ["magic-x64" "x64"]]]
   ["MAGIC `develop`" [["develop-arm64" "arm64"] ["develop-x64" "x64"]]]
   ["ClojureCLR" [["clr-mono-arm64" "Mono arm64"] ["clr-mono-x64" "Mono x64"]
                  ["clr-net8-x64" ".NET 8 x64"] ["clr-net10-arm64" ".NET 10 arm64"]
                  ["clr-net10-x64" ".NET 10 x64"]]]])

(defn read-tsv [file]
  (->> (str/split-lines (slurp (str file ".tsv")))
       (map #(str/split % #"\t"))
       (remove #(= "runtime" (first %)))
       (map (fn [[section form result]] [[section form] result]))))

(def results (into {} (for [[_ runs] columns [file _] runs]
                        [file (into {} (read-tsv file))])))

(def rows (map first (read-tsv "jvm")))

(doseq [[file rs] results]
  (assert (= (set rows) (set (keys rs))) (str file " has other forms than jvm.tsv")))

(defn code [r]
  (cond (= r "n/a") "n/a"
        (str/starts-with? r "throws ") (str "throws `" (subs r 7) "`")
        :else (str "`" r "`")))

(defn join-and [xs]
  (if (< (count xs) 2) (first xs) (str (str/join ", " (butlast xs)) " and " (last xs))))

(defn cell [runs row]
  (let [groups (->> runs
                    (map (fn [[file label]] [(get-in results [file row]) label]))
                    (partition-by first)
                    (reduce (fn [acc grp]
                              (let [r (ffirst grp)]
                                (if-let [i (first (keep-indexed #(when (= r (first %2)) %1) acc))]
                                  (update-in acc [i 1] into (map second grp))
                                  (conj acc [r (mapv second grp)]))))
                            []))]
    (if (= 1 (count groups))
      (code (ffirst groups))
      (str/join ", " (for [[r labels] groups] (str (code r) " on " (join-and labels)))))))

(doseq [section-rows (partition-by first rows)
        :let [section (ffirst section-rows)]]
  (println (str "### " section "\n"))
  (println (str "| Form | " (str/join " | " (map first columns)) " |"))
  (println (str "|---" (apply str (repeat (count columns) "|---")) "|"))
  (doseq [row section-rows]
    (println (str "| `" (str/replace (second row) "|" "\\|") "` | "
                  (str/join " | " (for [[_ runs] columns] (cell runs row))) " |")))
  (println))
```

## Results

Generated by `merge.clj`.

### Primitive NaN

| Form | JVM | MAGIC, this branch | MAGIC `develop` | ClojureCLR |
|---|---|---|---|---|
| `((fn [^double x] (byte x)) ##NaN)` | throws `IllegalArgumentException` | throws `ArgumentException` | `0` | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `((fn [^double x] (sbyte x)) ##NaN)` | n/a | throws `ArgumentException` | `0` | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `((fn [^double x] (short x)) ##NaN)` | throws `IllegalArgumentException` | throws `ArgumentException` | `0` | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `((fn [^double x] (ushort x)) ##NaN)` | n/a | throws `ArgumentException` | `0` | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `((fn [^double x] (int x)) ##NaN)` | `0` | `0` | `0` on arm64, `-2147483648` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-2147483648` on Mono x64 and .NET 8 x64 |
| `((fn [^double x] (uint x)) ##NaN)` | n/a | `0` | `0` | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `((fn [^double x] (long x)) ##NaN)` | `0` | `0` | `0` on arm64, `-9223372036854775808` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-9223372036854775808` on Mono x64 and .NET 8 x64 |
| `((fn [^double x] (ulong x)) ##NaN)` | n/a | `0` | `0` | throws `OverflowException` |
| `((fn [^double x] (char x)) ##NaN)` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(let [x (float ##NaN)] (byte x))` | throws `IllegalArgumentException` | throws `ArgumentException` | `0` | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(let [x (float ##NaN)] (sbyte x))` | n/a | throws `ArgumentException` | `0` | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(let [x (float ##NaN)] (short x))` | throws `IllegalArgumentException` | throws `ArgumentException` | `0` | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(let [x (float ##NaN)] (ushort x))` | n/a | throws `ArgumentException` | `0` | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(let [x (float ##NaN)] (int x))` | `0` | `0` | `0` on arm64, `-2147483648` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-2147483648` on Mono x64 and .NET 8 x64 |
| `(let [x (float ##NaN)] (uint x))` | n/a | `0` | `0` | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(let [x (float ##NaN)] (long x))` | `0` | `0` | `0` on arm64, `-9223372036854775808` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-9223372036854775808` on Mono x64 and .NET 8 x64 |
| `(let [x (float ##NaN)] (ulong x))` | n/a | `0` | `0` | throws `OverflowException` |
| `(let [x (float ##NaN)] (char x))` | throws `IllegalArgumentException` | throws `ArgumentException` | `(char 0)` | throws `ArgumentException` |

### Boxed NaN

| Form | JVM | MAGIC, this branch | MAGIC `develop` | ClojureCLR |
|---|---|---|---|---|
| `(byte (identity ##NaN))` | `0` | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(sbyte (identity ##NaN))` | n/a | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(short (identity ##NaN))` | `0` | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(ushort (identity ##NaN))` | n/a | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(int (identity ##NaN))` | `0` | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(uint (identity ##NaN))` | n/a | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(long (identity ##NaN))` | `0` | `0` | `0` on arm64, `-9223372036854775808` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-9223372036854775808` on Mono x64 and .NET 8 x64 |
| `(ulong (identity ##NaN))` | n/a | `0` | throws `OverflowException` | throws `OverflowException` |
| `(char (identity ##NaN))` | `(char 0)` | `(char 0)` | `(char 0)` on arm64, throws `ArgumentException` on x64 | `(char 0)` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(byte (identity (float ##NaN)))` | `0` | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(sbyte (identity (float ##NaN)))` | n/a | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(short (identity (float ##NaN)))` | `0` | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(ushort (identity (float ##NaN)))` | n/a | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(int (identity (float ##NaN)))` | `0` | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(uint (identity (float ##NaN)))` | n/a | `0` | `0` on arm64, throws `ArgumentException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(long (identity (float ##NaN)))` | `0` | `0` | `0` on arm64, `-9223372036854775808` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-9223372036854775808` on Mono x64 and .NET 8 x64 |
| `(ulong (identity (float ##NaN)))` | n/a | `0` | throws `OverflowException` | throws `OverflowException` |
| `(char (identity (float ##NaN)))` | `(char 0)` | `(char 0)` | `(char 0)` on arm64, throws `ArgumentException` on x64 | `(char 0)` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |

### Infinity

| Form | JVM | MAGIC, this branch | MAGIC `develop` | ClojureCLR |
|---|---|---|---|---|
| `((fn [^double x] (byte x)) ##Inf)` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `((fn [^double x] (sbyte x)) ##Inf)` | n/a | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `((fn [^double x] (short x)) ##Inf)` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `((fn [^double x] (ushort x)) ##Inf)` | n/a | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `((fn [^double x] (int x)) ##Inf)` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `((fn [^double x] (uint x)) ##Inf)` | n/a | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `((fn [^double x] (long x)) ##Inf)` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `((fn [^double x] (ulong x)) ##Inf)` | n/a | throws `ArgumentException` | throws `ArgumentException` | throws `OverflowException` |
| `((fn [^double x] (char x)) ##Inf)` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(byte (identity ##-Inf))` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(sbyte (identity ##-Inf))` | n/a | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(short (identity ##-Inf))` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(ushort (identity ##-Inf))` | n/a | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(int (identity ##-Inf))` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(uint (identity ##-Inf))` | n/a | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(long (identity ##-Inf))` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(ulong (identity ##-Inf))` | n/a | throws `ArgumentException` | throws `OverflowException` | throws `OverflowException` |
| `(char (identity ##-Inf))` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |

### Boxed fractions

| Form | JVM | MAGIC, this branch | MAGIC `develop` | ClojureCLR |
|---|---|---|---|---|
| `(byte (identity 2.7))` | `2` | `2` | `2` | `2` |
| `(int (identity 2.7))` | `2` | `2` | `2` | `2` |
| `(long (identity 2.7))` | `2` | `2` | `2` | `2` |
| `(ulong (identity 2.7))` | n/a | `2` | `3` | `3` |
| `(char (identity 2.7))` | `(char 2)` | `(char 2)` | `(char 2)` | `(char 2)` |
| `(byte (identity -0.5))` | `0` | `0` | `0` | `0` |
| `(int (identity -0.5))` | `0` | `0` | `0` | `0` |
| `(long (identity -0.5))` | `0` | `0` | `0` | `0` |
| `(ulong (identity -0.5))` | n/a | `0` | `0` | `0` |
| `(char (identity -0.5))` | `(char 0)` | `(char 0)` | `(char 0)` | `(char 0)` |
| `(byte (identity -1.5))` | `-1` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(int (identity -1.5))` | `-1` | `-1` | `-1` | `-1` |
| `(long (identity -1.5))` | `-1` | `-1` | `-1` | `-1` |
| `(ulong (identity -1.5))` | n/a | throws `ArgumentException` | throws `OverflowException` | throws `OverflowException` |
| `(char (identity -1.5))` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(byte (identity (float 2.7)))` | `2` | `2` | `2` | `2` |
| `(int (identity (float 2.7)))` | `2` | `2` | `2` | `2` |
| `(long (identity (float 2.7)))` | `2` | `2` | `2` | `2` |
| `(ulong (identity (float 2.7)))` | n/a | `2` | `3` | `3` |
| `(char (identity (float 2.7)))` | `(char 2)` | `(char 2)` | `(char 2)` | `(char 2)` |
| `(byte (identity 7/2))` | `3` | `3` | `3` | `3` |
| `(int (identity 7/2))` | `3` | `3` | `3` | `3` |
| `(long (identity 7/2))` | `3` | `3` | `3` | `3` |
| `(ulong (identity 7/2))` | n/a | `3` | `4` | `4` |
| `(char (identity 7/2))` | `(char 3)` | `(char 3)` | `(char 3)` | `(char 3)` |
| `(byte (identity -3/2))` | `-1` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(int (identity -3/2))` | `-1` | `-1` | `-1` | `-1` |
| `(long (identity -3/2))` | `-1` | `-1` | `-1` | `-1` |
| `(ulong (identity -3/2))` | n/a | throws `ArgumentException` | throws `OverflowException` | throws `OverflowException` |
| `(char (identity -3/2))` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(byte (identity 3.5M))` | `3` | `3` | `3` | `3` |
| `(int (identity 3.5M))` | `3` | `3` | `3` | `3` |
| `(long (identity 3.5M))` | `3` | `3` | `3` | `3` |
| `(ulong (identity 3.5M))` | n/a | `3` | `3` | `3` |
| `(char (identity 3.5M))` | `(char 3)` | `(char 3)` | `(char 3)` | `(char 3)` |
| `(byte (identity (decimal 3.5)))` | n/a | `3` | `3` | `3` |
| `(int (identity (decimal 3.5)))` | n/a | `3` | `3` | `3` |
| `(long (identity (decimal 3.5)))` | n/a | `3` | `3` | `3` |
| `(ulong (identity (decimal 3.5)))` | n/a | `3` | `4` | `4` |
| `(char (identity (decimal 3.5)))` | n/a | `(char 3)` | `(char 3)` | `(char 3)` |

### Primitive fractions

| Form | JVM | MAGIC, this branch | MAGIC `develop` | ClojureCLR |
|---|---|---|---|---|
| `((fn [^double x] (byte x)) -0.5)` | `0` | throws `ArgumentException` | throws `ArgumentException` | `0` |
| `((fn [^double x] (int x)) -0.5)` | `0` | `0` | `0` | `0` |
| `((fn [^double x] (uint x)) -0.5)` | n/a | throws `ArgumentException` | throws `ArgumentException` | `0` |
| `((fn [^double x] (ulong x)) -0.5)` | n/a | throws `ArgumentException` | throws `ArgumentException` | `0` |
| `((fn [^double x] (char x)) -0.5)` | throws `IllegalArgumentException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |

### Boxed ulong range

| Form | JVM | MAGIC, this branch | MAGIC `develop` | ClojureCLR |
|---|---|---|---|---|
| `(ulong (identity 18446744073709551615N))` | n/a | `18446744073709551615` | `18446744073709551615` | `18446744073709551615` |
| `(ulong (identity (biginteger 18446744073709551615)))` | n/a | `18446744073709551615` | `18446744073709551615` | `18446744073709551615` |
| `(ulong (identity 36893488147419103231/2))` | n/a | `18446744073709551615` | `18446744073709549568` | `18446744073709549568` |
| `(ulong (identity 18446744073709551615.9M))` | n/a | `18446744073709551615` | `18446744073709551615` | `18446744073709551615` |
| `(ulong (identity 1e19))` | n/a | `10000000000000000000` | `10000000000000000000` | `10000000000000000000` |
| `(ulong (identity -1))` | n/a | throws `ArgumentException` | throws `OverflowException` | throws `OverflowException` |
| `(ulong (identity -1N))` | n/a | throws `ArgumentException` | `18446744073709551615` | `18446744073709551615` |
| `(ulong (identity (biginteger -1)))` | n/a | throws `ArgumentException` | throws `OverflowException` | throws `OverflowException` |
| `(ulong (identity -1.5M))` | n/a | throws `ArgumentException` | throws `OverflowException` | throws `OverflowException` |
| `(ulong (identity (decimal -1.5)))` | n/a | throws `ArgumentException` | throws `OverflowException` | throws `OverflowException` |
| `(ulong (identity 18446744073709551616N))` | n/a | throws `ArgumentException` | throws `OverflowException` | throws `OverflowException` |
| `(ulong (identity (decimal 1e20)))` | n/a | throws `ArgumentException` | throws `OverflowException` | throws `OverflowException` |
| `(sbyte (identity (ulong 18446744073709551615)))` | n/a | throws `ArgumentException` | `-1` | `-1` |
| `(short (identity (ulong 18446744073709551615)))` | n/a | throws `ArgumentException` | `-1` | `-1` |
| `(ushort (identity (ulong 18446744073709551615)))` | n/a | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(long (identity (ulong 18446744073709551615)))` | n/a | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |

### Precision

| Form | JVM | MAGIC, this branch | MAGIC `develop` | ClojureCLR |
|---|---|---|---|---|
| `(byte (identity (Decimal/Parse "255.99999999999999999")))` | n/a | `255` | `255` | `255` |
| `(uint (identity (Decimal/Parse "4294967295.99999999")))` | n/a | `4294967295` | `4294967295` | `4294967295` |
| `(long (identity (Decimal/Parse "9007199254740993")))` | n/a | `9007199254740993` | `9007199254740992` | `9007199254740992` |
| `(ulong (identity (Decimal/Parse "9007199254740993")))` | n/a | `9007199254740993` | `9007199254740993` | `9007199254740993` |
| `(long (identity (Decimal/Parse "9223372036854775808")))` | n/a | throws `ArgumentException` | `9223372036854775807` on arm64, `-9223372036854775808` on x64 | `9223372036854775807` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-9223372036854775808` on Mono x64 and .NET 8 x64 |
| `(short (identity 32767.999999999999999M))` | throws `IllegalArgumentException` | throws `ArgumentException` | `32767` | `32767` |
| `(int (identity 2147483647.99999999999M))` | throws `ArithmeticException` | throws `ArgumentException` | throws `ArgumentException` | throws `ArgumentException` |
| `(long (identity 9007199254740993M))` | `9007199254740992` | `9007199254740992` | `9007199254740992` | `9007199254740992` |
| `(ulong (identity 9007199254740993M))` | n/a | `9007199254740993` | `9007199254740993` | `9007199254740993` |
| `(long (identity 9007199254740993N))` | `9007199254740993` | `9007199254740993` | `9007199254740993` | `9007199254740993` |
| `(long (identity 18014398509481987/2))` | `9007199254740993` | `9007199254740993` | `9007199254740993` | `9007199254740993` |

### Top of the range

| Form | JVM | MAGIC, this branch | MAGIC `develop` | ClojureCLR |
|---|---|---|---|---|
| `(let [x (float 2147483648)] (int x))` | `2147483647` | `-2147483648` | `-2147483648` | `-2147483648` on Mono arm64, Mono x64 and .NET 8 x64, `2147483647` on .NET 10 arm64 and .NET 10 x64 |
| `(let [x (float 4294967296)] (uint x))` | n/a | `4294967295` on arm64, `0` on x64 | `4294967295` on arm64, `0` on x64 | throws `ArgumentException` |
| `((fn [^double x] (long x)) 9.223372036854775807E18)` | `9223372036854775807` | `9223372036854775807` on arm64, `-9223372036854775808` on x64 | `9223372036854775807` on arm64, `-9223372036854775808` on x64 | `9223372036854775807` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-9223372036854775808` on Mono x64 and .NET 8 x64 |
| `(let [x (float 9.223372036854775807E18)] (long x))` | `9223372036854775807` | `9223372036854775807` on arm64, `-9223372036854775808` on x64 | `9223372036854775807` on arm64, `-9223372036854775808` on x64 | `9223372036854775807` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-9223372036854775808` on Mono x64 and .NET 8 x64 |
| `((fn [^double x] (ulong x)) 1.8446744073709552E19)` | n/a | `18446744073709551615` on arm64, `0` on x64 | `18446744073709551615` on arm64, `0` on x64 | `18446744073709551615` on Mono arm64, throws `OverflowException` on Mono x64, .NET 8 x64, .NET 10 arm64 and .NET 10 x64 |

### Unchecked casts

| Form | JVM | MAGIC, this branch | MAGIC `develop` | ClojureCLR |
|---|---|---|---|---|
| `(unchecked-byte (identity ##NaN))` | `0` | `0` | `0` | `0` |
| `(unchecked-short (identity ##NaN))` | `0` | `0` | `0` | `0` |
| `(unchecked-int (identity ##NaN))` | `0` | `0` on arm64, `-2147483648` on x64 | `0` on arm64, `-2147483648` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-2147483648` on Mono x64 and .NET 8 x64 |
| `(unchecked-long (identity ##NaN))` | `0` | `0` on arm64, `-9223372036854775808` on x64 | `0` on arm64, `-9223372036854775808` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-9223372036854775808` on Mono x64 and .NET 8 x64 |
| `(unchecked-char (identity ##NaN))` | `(char 0)` | `(char 0)` | `(char 0)` | `(char 0)` |
| `((fn [^double x] (unchecked-int x)) ##NaN)` | `0` | `0` on arm64, `-2147483648` on x64 | `0` on arm64, `-2147483648` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-2147483648` on Mono x64 and .NET 8 x64 |
| `((fn [^double x] (unchecked-long x)) ##NaN)` | `0` | `0` on arm64, `-9223372036854775808` on x64 | `0` on arm64, `-9223372036854775808` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-9223372036854775808` on Mono x64 and .NET 8 x64 |
| `(unchecked-int 1e20)` | `2147483647` | `-1` on arm64, `-2147483648` on x64 | `-1` on arm64, `-2147483648` on x64 | `-1` on Mono arm64, `-2147483648` on Mono x64 and .NET 8 x64, `2147483647` on .NET 10 arm64 and .NET 10 x64 |
| `(unchecked-int -1e20)` | `-2147483648` | `0` on arm64, `-2147483648` on x64 | `0` on arm64, `-2147483648` on x64 | `0` on Mono arm64, `-2147483648` on Mono x64, .NET 8 x64, .NET 10 arm64 and .NET 10 x64 |
| `(unchecked-long 1e20)` | `9223372036854775807` | `9223372036854775807` on arm64, `-9223372036854775808` on x64 | `9223372036854775807` on arm64, `-9223372036854775808` on x64 | `9223372036854775807` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `-9223372036854775808` on Mono x64 and .NET 8 x64 |
| `((fn [^double x] (unchecked-int x)) 1e20)` | `2147483647` | `-1` on arm64, `-2147483648` on x64 | `-1` on arm64, `-2147483648` on x64 | `-1` on Mono arm64, `-2147483648` on Mono x64 and .NET 8 x64, `2147483647` on .NET 10 arm64 and .NET 10 x64 |
| `(binding [*unchecked-math* true] (eval '((fn [^double x] (int x)) 1e20)))` | `2147483647` | `-1` on arm64, `-2147483648` on x64 | `-1` on arm64, `-2147483648` on x64 | `-1` on Mono arm64, `-2147483648` on Mono x64 and .NET 8 x64, `2147483647` on .NET 10 arm64 and .NET 10 x64 |

### Other conversions to an integer

| Form | JVM | MAGIC, this branch | MAGIC `develop` | ClojureCLR |
|---|---|---|---|---|
| `(vec (int-array [##NaN]))` | `[0]` | `[0]` on arm64, `[-2147483648]` on x64 | `[0]` on arm64, `[-2147483648]` on x64 | `[0]` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `[-2147483648]` on Mono x64 and .NET 8 x64 |
| `(vec (long-array [##NaN]))` | `[0]` | `[0]` on arm64, `[-9223372036854775808]` on x64 | `[0]` on arm64, `[-9223372036854775808]` on x64 | `[0]` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `[-9223372036854775808]` on Mono x64 and .NET 8 x64 |
| `(vec (short-array [##NaN]))` | `[0]` | `[0]` | `[0]` | `[0]` |
| `(vec (byte-array [##NaN]))` | `[0]` | `[0]` | `[0]` | `[0]` |
| `(vec (int-array 2 ##NaN))` | `[0 0]` | `[0 0]` on arm64, `[-2147483648 -2147483648]` on x64 | `[0 0]` on arm64, `[-2147483648 -2147483648]` on x64 | `[0 0]` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `[-2147483648 -2147483648]` on Mono x64 and .NET 8 x64 |
| `(vec (int-array [2.7 -2.7]))` | `[2 -2]` | `[2 -2]` | `[2 -2]` | `[2 -2]` |
| `(vec (int-array [1e20]))` | `[2147483647]` | `[-1]` on arm64, `[-2147483648]` on x64 | `[-1]` on arm64, `[-2147483648]` on x64 | `[-1]` on Mono arm64, `[-2147483648]` on Mono x64 and .NET 8 x64, `[2147483647]` on .NET 10 arm64 and .NET 10 x64 |
| `(get "abc" ##NaN)` | `(char 97)` | `(char 97)` on arm64, `nil` on x64 | `(char 97)` on arm64, `nil` on x64 | `(char 97)` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `nil` on Mono x64 and .NET 8 x64 |
| `(get "abc" 1.9)` | `(char 98)` | `(char 98)` | `(char 98)` | `(char 98)` |
| `(get (int-array [7 8]) ##NaN)` | `7` | `7` on arm64, `nil` on x64 | `7` on arm64, `nil` on x64 | `7` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `nil` on Mono x64 and .NET 8 x64 |
| `(contains? "abc" ##NaN)` | `true` | `true` on arm64, `false` on x64 | `true` on arm64, `false` on x64 | `true` on Mono arm64, .NET 10 arm64 and .NET 10 x64, `false` on Mono x64 and .NET 8 x64 |
| `(count (object-array ##NaN))` | `0` | `0` on arm64, throws `OutOfMemoryException` on x64 | `0` on arm64, throws `OutOfMemoryException` on x64 | `0` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `OutOfMemoryException` on Mono x64, throws `OverflowException` on .NET 8 x64 |
| `(nth [7 8] ##NaN)` | `7` | `7` | `7` on arm64, throws `ArgumentOutOfRangeException` on x64 | `7` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `ArgumentException` on Mono x64 and .NET 8 x64 |
| `(nth "ab" 1.9)` | `(char 98)` | `(char 98)` | `(char 98)` | `(char 98)` |
| `(aget (int-array [7 8]) ##NaN)` | `7` | `7` | `7` on arm64, throws `IndexOutOfRangeException` on x64 | `7` on Mono arm64, .NET 10 arm64 and .NET 10 x64, throws `IndexOutOfRangeException` on Mono x64 and .NET 8 x64 |
| `(sort (fn [a b] ##NaN) [3 1 2])` | `(3 1 2)` | `(3 1 2)` | `(3 1 2)` | `(3 1 2)` |

