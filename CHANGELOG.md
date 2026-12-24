# Changelog

## Unreleased

### Compiler
- `(. obj -foo x)` calls a method named `-foo`, as on JVM Clojure. Before, it read the field `foo` and dropped `x` - [#268](https://github.com/flybot-sg/magic/issues/268).
- A `defn` that calls itself passes and returns primitives through its hinted arity, and no longer allocates a new fn on each call under direct linking - [#257](https://github.com/flybot-sg/magic/issues/257).
- A type name resolves to the newest definition of a redefined `deftype` or `defrecord` - [#253](https://github.com/flybot-sg/magic/issues/253).
- A generic type whose type arguments live in another assembly compiles, such as ``List`1[clojure.lang.Keyword]``. Before, it failed with a `NullReferenceException`.
- **Breaking:** a deferred `:import` that fails throws `TypeNotFoundException`, still with the unloaded-DLL hint. Before, it threw `InvalidOperationException` - [#253](https://github.com/flybot-sg/magic/issues/253).
- A `reify` object no longer carries the reader's source position as metadata, as on Clojure JVM - [#292](https://github.com/flybot-sg/magic/issues/292).
- `set!` on an untyped target boxes a primitive value instead of failing with `InvalidProgramException`. It returns the value it was given, as on Clojure JVM. Before, it returned the converted value - [#302](https://github.com/flybot-sg/magic/issues/302).
- **Breaking:** `set!` on a method, an immutable local or a missing member is a compile error, and on an untyped `(.-foo x)` it writes the member. Before, it did nothing, or failed with `InvalidProgramException` if its value was used - [#308](https://github.com/flybot-sg/magic/issues/308).
- `set!` works on a type-hinted target such as `(set! ^long n 5)`. Inside a `deftype` method, `(set! (.-n ^T other) 9)` writes to `other` instead of `this`, and `(set! (.-n this) 9)` works in a closure - [#308](https://github.com/flybot-sg/magic/issues/308).
- **Breaking:** an untyped `(.-foo x)` reads a field, else a property, and throws `ArgumentException` if there is neither. Before, it called a zero-argument method named `foo`, even when `x` had a field `foo`, so `.-meta` on a record with a `meta` field returned the record's metadata.
- **Breaking:** `(. x (foo))` only calls a method, as on Clojure JVM, and throws `ArgumentException` if there is none. Before, it read a field or property named `foo` when the compiler found no such method.
- **Breaking:** a static target only matches static methods, and an instance target only instance methods. `(. Object GetHashCode)` and `(.NewGuid (Guid/Empty))` are compile errors instead of failing with `InvalidProgramException`. So is a call to a static method that doesn't exist, such as `(String/Nope 1)`, as on Clojure JVM. Before, it threw `ArgumentException` when it ran. `(String/IsNullOrEmpty "a" "b")` throws `ArgumentException` instead of ignoring the extra argument.

### Runtime
- `Clojure.dll` and `Magic.Runtime.dll` target .NET Framework 4.8 instead of 4.7.1, so `nos` needs Mono 6.x - [#258](https://github.com/flybot-sg/magic/issues/258).
- `future-cancel` no longer throws on .NET 5+ and IL2CPP. As on the JVM, it cancels only a blocked future - [#259](https://github.com/flybot-sg/magic/issues/259).
- `sys-func` and `sys-action` resolve a short type name through the namespace's imports, so an ambiguous name such as `Timer` no longer breaks the delegate - [#254](https://github.com/flybot-sg/magic/issues/254).
- **Breaking:** on Mono, `RT.classForName` no longer resolves an unimported short type name, following Clojure JVM and ClojureCLR - [#254](https://github.com/flybot-sg/magic/issues/254).
- **Breaking:** `Magic.Runtime.FindType` and `FindTypeOrThrow` are gone. Type lookup is `clojure.lang.RT.classForName` - [#253](https://github.com/flybot-sg/magic/issues/253).
- As on the JVM, `re-matches` must match the whole string, and a regex group that did not participate is `nil` instead of `""` - [#280](https://github.com/flybot-sg/magic/issues/280).
- `quot`, `rem` and `mod` on a BigDecimal truncate the quotient to an integer, keeping Java's scale: `(quot 10.0M 3)` is `3.0M`, where ClojureCLR gives `3M`. Before, it was `3.333333333M` - [#275](https://github.com/flybot-sg/magic/issues/275).
- `num` throws `InvalidCastException` on a non-number instead of returning it - [#275](https://github.com/flybot-sg/magic/issues/275).
- `rationalize` returns an integer or ratio unchanged instead of throwing `InvalidCastException` - [#275](https://github.com/flybot-sg/magic/issues/275).
- `bigdec` and `rationalize` read a subnormal double (below about `2.2e-308`) as its exact value. Before, they read it as a much larger one: `(rationalize 5e-324)` was about `1.1e-308` - [#283](https://github.com/flybot-sg/magic/issues/283).
- Syntax-quote qualifies an imported class, so a macro can call a static method of a class its caller didn't import, as on ClojureCLR - [#285](https://github.com/flybot-sg/magic/issues/285).
- The reader reads Clojure 1.12's array class symbols, such as `String/1`, and `^[long]` as `:param-tags` metadata, but the compiler supports neither yet - [#285](https://github.com/flybot-sg/magic/issues/285).
- **Breaking:** casting NaN to an integer follows the JVM, on every CPU. A primitive NaN gives `0` for `int`, `uint`, `long` and `ulong`, where `int` and `long` gave their minimum on x64. It throws `ArgumentException` for `byte`, `sbyte`, `short`, `ushort` and `char`, where all but a double cast to `char` gave `0`. A boxed NaN gives `0` for every target. Before, it threw or gave the minimum on x64, and `ulong` threw `OverflowException` on every CPU - [#296](https://github.com/flybot-sg/magic/issues/296).
- **Breaking:** a boxed number cast to `ulong` truncates and checks the range, as a cast to `long` does. `(ulong (identity 2.7))` and `(ulong (identity 7/2))` give `2` and `3` instead of `3` and `4`, and `(ulong (identity -1N))` throws instead of giving `18446744073709551615`. A value out of range throws `ArgumentException` instead of `OverflowException`. A boxed `ulong` above `Int64/MaxValue` cast to `sbyte` or `short` throws instead of wrapping to a negative - [#296](https://github.com/flybot-sg/magic/issues/296).
- A boxed `decimal` cast to an integer truncates exactly. Before, a cast to `long` went through a double: `(long (identity (Decimal/Parse "9007199254740993")))` gave `9007199254740992` - [#296](https://github.com/flybot-sg/magic/issues/296).
- **Breaking:** a `%` argument in `#()` must be `%`, `%&` or a positive integer such as `%2`, as in Clojure 1.12. `%2.0`, `%1N` and `%01` no longer read - [#285](https://github.com/flybot-sg/magic/issues/285).
- **Breaking:** at run time too, an instance target only matches instance members, and a static target only static methods. `(.Empty (identity "x"))` throws `ArgumentException` instead of reading the static field, and `set!` on it throws instead of writing the field. `(.NewGuid (identity (Guid/Empty)))` and `(Object/Equals 1)` also throw `ArgumentException`. Before, they failed with `IndexOutOfRangeException` and `TargetInvocationException`.
- A static call resolved at run time finds an inherited overloaded method, such as `(System.Text.UTF8Encoding/GetEncoding (identity "utf-8"))`. Before, it threw `ArgumentException`.

### Stdlib
- `clojure.core` has Clojure 1.11's `abs`, `NaN?`, `infinite?`, `parse-long`, `parse-double`, `parse-boolean`, `parse-uuid`, `random-uuid`, `update-vals`, `update-keys` and `iteration` - [#270](https://github.com/flybot-sg/magic/issues/270).
- `clojure.string/split` truncates a fractional limit, as on Clojure JVM: `2.7` gives at most 2 parts. Before, it rounded to 3. A BigInt, ratio or BigDecimal limit works instead of throwing `ArgumentException`.

## v0.14.0 - 2026-12-01

**The Unity Editor hot-reloads saved Clojure on MAGIC, the same compiler as the player.** Set the Editor runtime to MAGIC in Project Settings > MAGIC and run `nos build :dev` once. A save then re-evaluates the file with no restart. ClojureCLR stays in the package as the fallback until the next release.

**`load-file`, `load-string` and `clojure.main` scripts run, and errors report as on JVM Clojure.** `eval` throws a form's own exception. A compile error is a `CompilerException` with its file, line and phase. A reload compiles a file into one assembly, so later compiles no longer slow down. Hosts and tools meet several breaking changes: the compiler hook vars, `RT.Initialize`, `CodeLoadOrder`, `nos`'s command line and the `nostrand.deps` namespaces.

### Compiler
- A `loop` whose `recur` widens a binding whose init contains `fn`, `for` or `lazy-seq` now compiles to a DLL - [#179](https://github.com/flybot-sg/magic/issues/179).
- `eval` of a form that can only throw, such as `(throw ...)`, throws its exception instead of failing with `DefineMethod` - [#195](https://github.com/flybot-sg/magic/issues/195).
- A top-level macro that expands to `do` compiles and runs each form in turn, as on JVM Clojure - [#194](https://github.com/flybot-sg/magic/issues/194).
- **Breaking:** `magic.api/compile-namespace` and `compile-file` always write a DLL, and the `:write-files` option is gone - [#239](https://github.com/flybot-sg/magic/issues/239).
- A source file's `set!` of `*unchecked-math*`, `*warn-on-reflection*` or `*data-readers*` ends with that file instead of leaking into every file loaded or compiled after it - [#238](https://github.com/flybot-sg/magic/issues/238).
- `compile` and `nos build` report the file and line of an error, as `require` does - [#241](https://github.com/flybot-sg/magic/issues/241).
- `compile` reads `#=` under `*read-eval*` false, as `require` does - [#241](https://github.com/flybot-sg/magic/issues/241).
- `(load "part-one")` compiles to the DLL `load` looks for, so the part loads without its source - [#241](https://github.com/flybot-sg/magic/issues/241).
- **Breaking:** `eval` throws a form's runtime error as is, and reports a compile error as a located `:compile-syntax-check` `CompilerException` caused by the original; `require` and `load-file` make a runtime error their `:execution` error's cause. Before, these were a `TargetInvocationException` and a `ClojureException` - [#199](https://github.com/flybot-sg/magic/issues/199).
- A namespace whose top-level form calls a `void` method compiles to a DLL - [#199](https://github.com/flybot-sg/magic/issues/199).

### Runtime
- `CompilerException` carries its phase and location in `ex-data`, so `ex-triage` reports a syntax error, and an error in a file that `require` loads throws one too - [#197](https://github.com/flybot-sg/magic/issues/197), [#239](https://github.com/flybot-sg/magic/issues/239).
- `load-file`, `load-string`, `load-reader` and `clojure.main` scripts now run - [#192](https://github.com/flybot-sg/magic/issues/192).
- `load-file`, `load-string` and a hot reload compile a file into one assembly instead of one per top-level form, so compiles no longer slow down as reloads add up. Over 200 reloads of one file, a reload used to slow from 125 ms to 306 ms, and now takes a flat 105 ms - [#239](https://github.com/flybot-sg/magic/issues/239).
- `*file*` in a loaded file holds its path instead of `#eval#` - [#192](https://github.com/flybot-sg/magic/issues/192).
- `clojure.main` reports an uncaught error and exits 1, instead of crashing Mono - [#192](https://github.com/flybot-sg/magic/issues/192).
- **Breaking:** Recompiling `clojure.core` in a running process no longer disconnects the compiler. A host sets `clojure.lang.Compiler/Backend` instead of binding `*eval-form-fn*` and the other compiler hook vars, which are gone - [#186](https://github.com/flybot-sg/magic/issues/186).
- `nos` loads `user.cljr` and `user.cljc` at startup, like ClojureCLR - [#208](https://github.com/flybot-sg/magic/issues/208).
- **Breaking:** `RT.Initialize` takes no flags, only bootstraps, and throws when `clojure.core` is not loaded. A new `RT.Init()`, as on ClojureCLR, runs the rest once the host's load path is set: the `user` namespace and `user.clj` - [#215](https://github.com/flybot-sg/magic/issues/215).
- **Breaking:** `RuntimeBootstrapFlag.CodeLoadOrder` is replaced by ClojureCLR's `DisableFileLoad`. Namespaces load in ClojureCLR's order: the newer of a namespace's DLL and source on the load path, then an assembly already loaded - [#233](https://github.com/flybot-sg/magic/issues/233).

### Stdlib
- `root-cause`, and so `(pst)`, skips a `CompilerException` from `NO_SOURCE_FILE`, as on the JVM - [#197](https://github.com/flybot-sg/magic/issues/197).

### Nostrand
- `nos` ships its own namespaces as committed `.clj.dll` instead of compiling them in memory at every startup, so a short invocation starts roughly twice as fast. `bb build-runtime` recompiles them - [#183](https://github.com/flybot-sg/magic/issues/183).
- **Breaking:** The terminal tasks such as `repl` move from `nostrand.tasks` to a new `nostrand.cli`; unqualified names such as `nos repl` resolve as before - [#185](https://github.com/flybot-sg/magic/issues/185).
- `*load-paths*` holds each root once, and `set-load-path` drops roots it no longer names - [#182](https://github.com/flybot-sg/magic/issues/182).
- **Breaking:** Load-path and assembly roots pin to the directory they were added from, and `establish-project` takes the project root explicitly instead of reading the process directory; it owns both searches, so a second call switches projects rather than searching the first one first - [#187](https://github.com/flybot-sg/magic/issues/187).
- **Breaking:** `nos` runs its command line through `clojure.main`, as `clj -X` does: a failed task exits 1, tasks run in `user`, a bare task name no longer falls back to `clojure.core` (`nos println hi` exits 1), and `nos script.clj` no longer calls `-main` (`nos -m my.ns` does) - [#192](https://github.com/flybot-sg/magic/issues/192).
- **Breaking:** `nostrand.deps.basis`, `git` and `submodules` are renamed `magic.deps.*`, and `nostrand.deps.shell` is deleted - [#218](https://github.com/flybot-sg/magic/issues/218), [#221](https://github.com/flybot-sg/magic/issues/221).
- **Breaking:** `nos cli-repl` is removed; `nos repl` runs the same REPL after printing the version - [#218](https://github.com/flybot-sg/magic/issues/218).
- **Breaking:** `nostrand.tasks/production-flags` moves to `magic.deps.magic-edn` and `test-flags` is removed. Flags are keyed by symbol, not var, there and in the tasks' `:flags` - [#227](https://github.com/flybot-sg/magic/issues/227).
- `nos build :dev` builds the project's namespaces with direct linking and strongly-typed invokes off, so callers see a redefined fn, into `magic.edn`'s `:dev :out` - [#227](https://github.com/flybot-sg/magic/issues/227).
- A task in a dashed namespace runs, so `nos dotnet-tasks/build` finds `dotnet_tasks.clj` - [nasser/nostrand#33](https://github.com/nasser/nostrand/issues/33).

### Unity
- The package ships the MAGIC compiler and the `magic.deps` namespaces under `Editor/Compiler/`, Editor-only and loaded under `MAGIC_RUNTIME_IN_EDITOR` - [#202](https://github.com/flybot-sg/magic/issues/202).
- On the ClojureCLR Editor, `Magic.Unity.Clojure` runs ClojureCLR's full init, so `user.clj` loads and socket servers start - [#213](https://github.com/flybot-sg/magic/issues/213).
- On a MAGIC Editor, `Magic.Unity.Clojure` boots with the MAGIC compiler, so `eval` and loading a `.clj` work, and runs `RT.Init()`, as on the ClojureCLR Editor - [#215](https://github.com/flybot-sg/magic/issues/215).
- The ClojureCLR Editor loads namespaces from the source roots listed in a project's `reload.edn`, which `Magic.Unity.Clojure.SourceRoots` exposes for `ClojureReloader` to watch - [#217](https://github.com/flybot-sg/magic/issues/217).
- A MAGIC Editor puts the source paths of the project's deps file on `*load-paths*`, resolved as `nos` resolves them, and exposes them as `Magic.Unity.Clojure.SourceRoots` - [#217](https://github.com/flybot-sg/magic/issues/217).
- **Breaking:** A MAGIC Editor compiles a consumer's namespaces from the deps file's source paths instead of loading the DLLs `nos build` wrote under `Assets/`, which now load only in players - [#228](https://github.com/flybot-sg/magic/issues/228).
- A MAGIC Editor loads the project's namespaces from `nos build :dev`'s output, compiling from source only those whose source is newer, and compiles with the dev build's flags - [#232](https://github.com/flybot-sg/magic/issues/232).
- `ClojureReloader` hot-reloads in a MAGIC Editor too - [#236](https://github.com/flybot-sg/magic/issues/236).
- **Breaking:** `Magic.Unity.Clojure.GetVar` is renamed `Var`, and `GetVar<T>` is renamed `Deref<T>`, since it returns the var's value - [#213](https://github.com/flybot-sg/magic/issues/213).

### Tooling
- Every C# assembly carries the full commit SHA that the SDK's SourceLink stamps into `InformationalVersion`, so `nos version` reports `0.14.0+<sha>`. The csprojs no longer run `git describe` themselves, which ends the `+v0.11.0-0-g<hash>` form a tag checkout stamped since [#75](https://github.com/flybot-sg/magic/issues/75).

## v0.13.0 - 2026-09-09

**`nos build` copies a library's C# assemblies into the build output**, so shipping a compiled assembly to Unity takes no hand-written `File/Copy`, and Unity imports the plugin once instead of on every build. **Saving a `.clj`, `.cljc` or `.cljr` re-evaluates it in the ClojureCLR Editor**, on the one save rather than the third.

`nos build` also compiles with `*unchecked-math*` false, Clojure's default, so arithmetic and a narrowing cast throw on overflow instead of wrapping silently. Fifteen fixes across the compiler, runtime, stdlib and Mage align behaviour with JVM Clojure and ClojureCLR. The Editor runs ClojureCLR 1.11.0-flybot5.

### Compiler
- Calling something that is not a function throws a catchable `InvalidCastException`, the way JVM Clojure throws `ClassCastException`, instead of `InvalidProgramException: Invalid IL code`. The compiler boxes a value-typed callee before casting it to `IFn`, so the method it lands in verifies; `(1 2)` and `(let [x (int 1)] (x 2))` each produced a method the JIT refused to load - [#171](https://github.com/flybot-sg/magic/issues/171).
- `deftype`, `reify` and `proxy` bind a method to the slot it overrides rather than to one declaration of it, so a type can implement an interface that redeclares an inherited member. Writing `count` on `clojure.lang.IPersistentMap` used to fail with `No match binding method`, and naming the interface to get past it left the sibling declarations throwing `NotImplementedException` at run time. A return type hint on the method name picks between overloads that differ only in return type, as it does on ClojureCLR, and the compiler names the choices when the hint is missing - [#146](https://github.com/flybot-sg/magic/issues/146).
- A narrowing cast on a type-hinted primitive throws when the value does not fit instead of discarding the high bits, so `(int 4294967296)` on a `^long` throws `ArgumentException` rather than returning `0`, as on ClojureCLR and JVM Clojure - [#148](https://github.com/flybot-sg/magic/issues/148).
- A cast on a numeric literal behaves like the same cast at runtime: `(int 1.5)` returns 1 instead of 2, and an out-of-range literal like `(int 4294967296)` throws a catchable `ArgumentException` at runtime instead of aborting compilation with a bare `OverflowException` - [#153](https://github.com/flybot-sg/magic/issues/153).

### Runtime
- Casting a boxed `UInt64` converts instead of throwing `InvalidCastException`, so `(int (identity (ulong 1)))` returns 1 - [#151](https://github.com/flybot-sg/magic/issues/151).

### Stdlib
- `spit` and `writer` truncate the file they overwrite, and `:append` appends, matching the JVM. A write used to open at position 0 without truncating, so shorter content produced a mix of new and old bytes, and `:append` was silently dropped - [#155](https://github.com/flybot-sg/magic/issues/155).
- `#object[...]` prints the qualified type name, so `(pr-str (System.Text.StringBuilder.))` names `System.Text.StringBuilder` instead of `StringBuilder`. `print-tagged-object` wrote `.Name`, which drops the namespace and cannot identify a type, while `print-method` on the type object already wrote `.FullName` - [#142](https://github.com/flybot-sg/magic/issues/142).
- `pr-str` of an exception writes the `:message` value, so `#error` output carries the message instead of a bare `:message` key with nothing after it. The `:via` map was left with an odd number of forms - [#158](https://github.com/flybot-sg/magic/issues/158).
- `defn` records the qualified type name in an arglist `:tag`, so a hint like `^Regex` is stored as `System.Text.RegularExpressions.Regex` and resolves from any namespace instead of only where the import is in scope - [#162](https://github.com/flybot-sg/magic/issues/162).
- `sort` and `sort-by` carry the collection's metadata through to the sorted seq - [#163](https://github.com/flybot-sg/magic/issues/163).
- A namespace map prints its keys in the map's own order, so `#:a{...}` no longer reorders them once the map outgrows an array-map - [#165](https://github.com/flybot-sg/magic/issues/165).
- `clojure.pprint/pprint` writes collection metadata when `*print-meta*` is true, so a pretty-printed value carries its metadata like `pr` does - [#166](https://github.com/flybot-sg/magic/issues/166).
- `clojure.repl/doc` prints a special form's docstring once instead of repeating it after the "Please see" line - [#167](https://github.com/flybot-sg/magic/issues/167).
- `clojure.string/split` drops trailing empty strings, and a negative limit returns every part. `(split "a b " #" ")` returned `["a" "b" ""]`. `split-lines` gained a final `""` on a trailing newline, and the negative limit threw. A pattern that matches nothing at the start no longer adds a leading `""`, so `(split "abc" #"")` returns `["a" "b" "c"]` - [#174](https://github.com/flybot-sg/magic/issues/174).

### Mage
- `il/type`'s short arities work, so a caller can write `(il/type "Name" body)` instead of spelling out attributes, interfaces, supertype, generic parameters and custom attributes every time. Every arity below the 7-arity threw `ArityException` - [#143](https://github.com/flybot-sg/magic/issues/143).

### Nostrand
- `nos build` compiles with `*unchecked-math*` false, Clojure's default, so arithmetic and narrowing casts keep their overflow checks instead of wrapping silently. A namespace that wants wrapping sets the flag itself - [#149](https://github.com/flybot-sg/magic/issues/149).
- `nos build` copies the C# assemblies a library ships into the output dir, so a consumer no longer writes its own `File/Copy` to get them there. Point `:csharp-out` at a second dir to keep them out of `:out`, which `:clean?` deletes on every build: Unity then imports the plugin once and its GUID holds, instead of a new one on every build - [#144](https://github.com/flybot-sg/magic/issues/144).

### Unity
- The Editor loads ClojureCLR 1.11.0-flybot5, so both Editor runtimes agree on the stdlib fixes it carries. `spit` and `writer` truncate the file they overwrite, a printed double reads back equal, and `(long x)` on a boxed `UInt64` converts. `clojure.string/split` drops trailing empty strings, a stack frame names the code that ran, and a string, map or record hashes to the JVM's value - [clojure-1.11.0-flybot4](https://github.com/flybot-sg/clojure-clr/releases/tag/clojure-1.11.0-flybot4), [clojure-1.11.0-flybot5](https://github.com/flybot-sg/clojure-clr/releases/tag/clojure-1.11.0-flybot5).
- The package ships `Magic.Unity.ClojureReloader`, so saving a `.clj`, `.cljc` or `.cljr` re-evaluates it in the ClojureCLR Editor on the one save. A consumer's own `FileSystemWatcher` hook fires two or three events per save, so a reload took several saves before - [#157](https://github.com/flybot-sg/magic/issues/157).

## v0.12.1 - 2026-08-20

The Editor runs **ClojureCLR 1.11.0-flybot3**, so `sort` and `compare` order values there the way MAGIC does. `nos` also reads a submodule's `deps-clr.edn`, so a library can leave `deps.edn` to the JVM.

### Nostrand
- `:nos/submodule-paths` reads each submodule's `deps-clr.edn` when there is one, so a library can leave `deps.edn` to the JVM and declare its CLR paths in `deps-clr.edn`. A submodule without one keeps taking its `deps.edn` `:paths` - [#137](https://github.com/flybot-sg/magic/issues/137).

### Unity
- The Editor loads ClojureCLR 1.11.0-flybot3, which fixes `sort` and `compare` ordering, so it orders values the way MAGIC does - [clojure-1.11.0-flybot3](https://github.com/flybot-sg/clojure-clr/releases/tag/clojure-1.11.0-flybot3).
- Upgrading a project from `sg.flybot.magic.unity.dual` restores editor loading on the compiled DLLs it had excluded from the Editor, so `require` finds them again instead of failing with `Could not locate ...` on a namespace whose DLL is present - [#134](https://github.com/flybot-sg/magic/issues/134).

## v0.12.0 - 2026-08-18

One Unity package now ships **both** Clojure runtimes and the `MAGIC_RUNTIME_IN_EDITOR` define picks the Editor's. Also, `.cljr` sources load and compile, `nos` resolves a dependency tree the way `cljr` does (`deps-clr.edn` at every level, the same coordinate shorthands), and strings compare **ordinally**.

### Compiler
- `.cljr` files now load and compile. Reader conditionals are allowed only in `.cljc`, same as upstream - [#101](https://github.com/flybot-sg/magic/issues/101), [#106](https://github.com/flybot-sg/magic/issues/106).
- A namespace resolves to `.cljr`, `.cljc`, or `.clj` in that order, and each compiles to and loads from its matching DLL (`foo.cljc` emits `foo.cljc.dll`) - [#116](https://github.com/flybot-sg/magic/issues/116).
- A var with a registered intrinsic keeps its `:inline` expansion, so when the intrinsic declines the argument types the call still lowers through the inline to a static invocation, as on JVM Clojure and ClojureCLR, instead of falling back to a Var invoke. The `nth` intrinsic applies only at arity 2, so `(nth an-array i not-found)` keeps its bounds check - [#123](https://github.com/flybot-sg/magic/issues/123), [#129](https://github.com/flybot-sg/magic/issues/129).
- Recompiling `magic.analyzer.intrinsics` no longer empties the intrinsics registry, so `clojure.walk` and 11 compiler namespaces compile with intrinsics again - [#119](https://github.com/flybot-sg/magic/issues/119).
- A reader error surfaces instead of silently dropping the rest of the namespace; the read loop treated any exception as end of input. A top-level `nil` now compiles rather than ending the unit - [#104](https://github.com/flybot-sg/magic/issues/104).
- A missing namespace reports the searched load-path candidates instead of `Loading from embedded resources is not supported` - [#102](https://github.com/flybot-sg/magic/issues/102).
- A deferred `:import`, one whose type lives in a DLL that the same `ns` form's `:require` loads, no longer warns on stderr on every compile; the type resolves at runtime through `FindTypeOrThrow`, and the unloaded-DLL hint appears only when the import really fails - [#99](https://github.com/flybot-sg/magic/issues/99).

### Runtime
- Strings, symbols, and keywords compare by UTF-16 code unit instead of the machine's collation culture, so `compare` and `sort` order the same on every machine and match JVM Clojure - [#127](https://github.com/flybot-sg/magic/issues/127).
- A double literal too large for `Double` reads as positive or negative infinity per its sign instead of throwing, like the JVM reader - [#111](https://github.com/flybot-sg/magic/issues/111).

### Stdlib
- Doubles print with round-trip precision and the invariant culture, so `pr` output reads back to the identical value, and a locale with a comma decimal separator no longer changes the printed form - [#112](https://github.com/flybot-sg/magic/issues/112).

### Nostrand
- `nos` arguments are read with the real `EdnReader` instead of a 2016 fork of it, so `##Inf`, `##NaN`, namespaced map literals, and digit-leading keywords like `:1` can be typed on the command line; bare filesystem paths still pass through unchanged - [#114](https://github.com/flybot-sg/magic/issues/114).
- `nos` accepts the coordinate shorthands `clr.tools.deps` accepts and resolves them identically: inferred `:git/url`, legacy `:sha` and `:tag`, `:deps/root`, `:local/root` relative to its deps file, `:exclusions`. Unknown alias keys warn - [#109](https://github.com/flybot-sg/magic/issues/109).
- A dependency's `deps-clr.edn` is preferred over its `deps.edn`, `:deps` included, so a library declaring CLR-only paths there contributes them transitively and its assembly directory reaches `CLOJURE_LOAD_PATH` - [#107](https://github.com/flybot-sg/magic/issues/107).
- Running a `.cljc` file directly finds its `-main`; the extension was stripped by substring, so `runme.cljc` was looked up as namespace `runmec` - [#103](https://github.com/flybot-sg/magic/issues/103).

### Unity
- `sg.flybot.magic.unity` now ships **both** Clojure runtimes on the **Editor**. When the `MAGIC_RUNTIME_IN_EDITOR` scripting define symbol is unset (the default), it loads ClojureCLR. When it is set (via `Project Settings > MAGIC`), it loads MAGIC. **Player** builds always run MAGIC and are identical either way.
- ClojureCLR 1.11.0 plus the DLR is shipped as Editor-only with its EPL-1.0 / Apache-2.0 notices, both Editor states load without console noise, and compiled DLLs under `Assets` automatically get the same constraint as the package's MAGIC DLLs, so they follow the Editor runtime. `StockClojureCoexistence` is removed; the constraints subsume it. The default state needs API Compatibility Level `.NET Framework`; the settings page warns and offers a fix - [#120](https://github.com/flybot-sg/magic/issues/120).
- `sg.flybot.magic.unity.dual` and `bb gen-unity-dual` are retired; the runtime-selection constraint covers both Editor states in the one package.
- The editor import hooks recognize `.cljc.dll` and `.cljr.dll` compiled assemblies, not just `.clj.dll` - [#116](https://github.com/flybot-sg/magic/issues/116).

### Tooling
- New `bb sync-clojure-clr` downloads a [`flybot-sg/clojure-clr`](https://github.com/flybot-sg/clojure-clr) release into the package. `bb write-metas` creates missing constrained `.meta`s.
- `bb check-drift` (and `bb write-metas`) fails if any shipped DLL loses its runtime-selection constraint.
- `bb verify-dist` is reduced to the `nos version` smoke test.
- A failing `bb refresh-stdlib` or `bb test` exits non-zero, so CI actually fails on them; if any namespace fails to compile, no DLL is copied into `references/` - [#122](https://github.com/flybot-sg/magic/issues/122).
- Refresh owns every stdlib namespace outside the `clojure.core` family: `clojure.string`, `clojure.set`, and `clojure.walk` move out of the bootstrap set, and `bb check-drift` byte-verifies 28 stdlib DLLs instead of 25 - [#119](https://github.com/flybot-sg/magic/issues/119).
- `bb dev-compiler` runs both bootstrap passes, since only the second is the self-hosting fixpoint, and the MSBuild entry points rebuild the host after a C# edit instead of keeping a stale one. `bb check-drift`'s `skip-dlls` mode is removed.

### Docs
- New guides: architecture, bootstrap, development, and the `nos` CLI.
- The topic docs are rewritten with one owner per topic, cross-linked instead of restated.
- Root and component READMEs share one structure and keep Ramsey Nasser's original tutorials.
- Runtime import failure and the loader namespace as the portable contract are documented - [#99](https://github.com/flybot-sg/magic/issues/99).

## v0.11.0 - 2026-07-24

Mostly compiler fixes: never-returning branches emitted invalid IL, protocol-hinted parameters threw `InvalidCastException`, a named fn was not `identical?` to its own self-reference, several numeric literals and integer operations emitted wrong bytes or overflowed instead of promoting, and the last known sources of nondeterministic DLL bytes are gone.

### Compiler
- `if`/`cond` forms whose branches never return (throw or recur on both sides) no longer emit a dead branch past the end of the method, which the CLR rejected with a `VerificationException`. Constant-test ifs, like `cond`'s `(if :else expr nil)` expansion, are analyzed correctly too - [#54](https://github.com/flybot-sg/magic/issues/54).
- A parameter hinted with a protocol name stays `Object` and dispatches through the protocol fn, as upstream Clojure does. The hint used to narrow to the protocol's generated interface, so passing an `extend` / `extend-protocol` type threw `InvalidCastException` at the invoke boundary. A qualified tag, which is what `deftype` / `reify` specs expand to, still narrows - [#51](https://github.com/flybot-sg/magic/issues/51).
- A named fn's self-reference is the fn value itself, so `identical?` / `=` between them returns true, matching JVM and ClojureCLR. Reader source-location metadata is stripped from fn literals like upstream, so `(meta (fn [] 1))` is `nil` - [#52](https://github.com/flybot-sg/magic/issues/52), [#53](https://github.com/flybot-sg/magic/issues/53).
- When a type fails to resolve, the error hints at load-path DLLs matching the type's namespace prefix that are not loaded yet - [#70](https://github.com/flybot-sg/magic/issues/70).
- Reporting a wrong-arity instance-method call no longer throws an `ArityException` from the error reporter itself, masking the diagnostic - [#79](https://github.com/flybot-sg/magic/issues/79).
- `#inst`, `#uuid`, and any other literal without a dedicated emitter no longer throw `load-constant not implemented` when embedded in compiled source; they are written as a `print-dup` string and read back with `RT.readString` at load - [#83](https://github.com/flybot-sg/magic/issues/83).
- Unsigned integer constants keep their exact bits: a `UInt32` above `Int32/MaxValue` no longer throws `Value was either too large or too small` during emission, and a `UInt64` constant no longer emits corrupted IL through mage's untyped `Emit` dispatch - [#85](https://github.com/flybot-sg/magic/issues/85), [#88](https://github.com/flybot-sg/magic/issues/88).
- Widening an unsigned value to `long` zero-extends instead of sign-extending, so `(long UInt32/MaxValue)` is `4294967295`, not `-1`; the conversion opcode is chosen from the source type's signedness - [#87](https://github.com/flybot-sg/magic/issues/87).
- Casting an `Object` to a narrow numeric type (`Char`, `SByte`, `Int16`, `UInt16`, `UInt32`, `UInt64`) goes through the matching `RT` cast, so `(char x)` or `(int x)` on a boxed value no longer throws `InvalidCastException` - [#91](https://github.com/flybot-sg/magic/issues/91).
- Integer arithmetic promotes narrow operands to `long` like Clojure's numeric tower, so `(inc Int32/MaxValue)` is `2147483648` and `(inc UInt32/MaxValue)` is `4294967296` instead of overflowing or wrapping to a smaller type - [#92](https://github.com/flybot-sg/magic/issues/92), [#93](https://github.com/flybot-sg/magic/issues/93).

### Deterministic compilation
- Reusable-type selection and loop binding-type inference iterate their candidate sets in a sorted order instead of hash order, removing the last known ways unchanged sources could compile to different bytes across processes - [#60](https://github.com/flybot-sg/magic/issues/60), [#68](https://github.com/flybot-sg/magic/issues/68).
- The type-name gensym counter resets per file-writing compile unit, so editing an unrelated nostrand namespace no longer renumbers every committed DLL - [#64](https://github.com/flybot-sg/magic/issues/64).

### Runtime
- Every eval on Mono registered a dead extra dynamic assembly; the duplicate `DefineDynamicAssembly` call, leftover upstream debug code, is gone - [#77](https://github.com/flybot-sg/magic/issues/77).

### Nostrand
- New `nos where` prints the directory of the runtime the running host actually loaded - [#72](https://github.com/flybot-sg/magic/issues/72).
- `CLOJURE_LOAD_PATH` entries are absolute, so a loader scanning it finds native assemblies from any working directory, as on ClojureCLR - [#62](https://github.com/flybot-sg/magic/issues/62).
- A `deps.edn` without `:aliases` no longer throws a `NullReferenceException` when aliases are requested, undeclared aliases warn on stderr like tools.deps does, and a missing or malformed deps file is reported by name - [#55](https://github.com/flybot-sg/magic/issues/55).
- `nos test` can skip individual `deftest` vars via `:exclude-vars` in `magic.edn`'s `:test` config, not just whole namespaces, so a lib with a few platform-specific tests still runs the rest - [#96](https://github.com/flybot-sg/magic/issues/96).

### Unity
- Nine orphaned `clojure.tools.analyzer*` DLLs, excluded from the deploy target since the monorepo's first commit and last compiled in 2022, are dropped from `Export/` so they stop shipping in every player build - [#66](https://github.com/flybot-sg/magic/issues/66).

### Tooling
- The `SourceRevisionId` stamped into `Clojure.dll` and `Magic.Runtime.dll` includes release tags, so from this release on a build at a tag checkout stamps `0.11.0+v0.11.0-0-g<hash>` instead of a bare commit hash. Develop builds, where no release tag exists, keep the bare hash - [#75](https://github.com/flybot-sg/magic/issues/75).
- `bb refresh-stdlib` no longer flags the bootstrap-owned DLLs as missing source on every run - [#81](https://github.com/flybot-sg/magic/issues/81).

### Docs
- New [`docs/native-assemblies.md`](docs/native-assemblies.md): loading a precompiled C# assembly on the CLR via a loader namespace that scans `CLOJURE_LOAD_PATH`, and how to rebuild the committed native DLLs byte-stably - [#62](https://github.com/flybot-sg/magic/issues/62), [#74](https://github.com/flybot-sg/magic/issues/74).

## v0.10.0 - 2026-07-14

Compilation is now deterministic, so rebuilding unchanged sources reproduces the committed DLLs byte-for-byte, and CI catches a stale binary with a plain byte diff. The `bb` tasks got simpler from it too.

### Deterministic compilation
- Emission is deterministic and machine-independent: members emit in a stable content-derived order, sorts ignore the locale, `:file` metadata is load-relative, the `gensym` counter and the `type-lookup` cache reset per compile unit, and the saved assembly gets a zeroed PE timestamp and a content-derived MVID. The same tree compiles to identical bytes on macOS and Linux - [#43](https://github.com/flybot-sg/magic/issues/43), [#48](https://github.com/flybot-sg/magic/issues/48).
- `bb check-drift` byte-diffs the committed DLLs against a rebuild, and CI runs it on every PR. A single `dll-sources.edn` replaces the two source-SHA manifests, and a stale binary now fails CI no matter what made it stale - [#43](https://github.com/flybot-sg/magic/issues/43).
- `(load ...)` sub-file DLLs compile as explicit units after their parent, so `core_clr` and the `pprint` sub-files finally regenerate; they had been frozen at their 2020/2022 upstream bytes - [#45](https://github.com/flybot-sg/magic/issues/45).
- `AssemblyVersion` is pinned to `1.0.0.0`, and the release version lives in `FileVersion` / `InformationalVersion` (what `nos version` reports). Every emitted `.clj.dll` bakes `Clojure.dll`'s identity into its AssemblyRef, so deriving it from `version.edn` would have rewritten the whole committed DLL set on each release.

### Stdlib
- In `clojure.spec.alpha`, regex ops (`s/cat`, `s/*`, `s/alt`, ...) no longer throw `No matching clause`. The committed spec DLL predated the qualified-keyword `hasheq` change, so its `case` jump tables were keyed on the old hashes; the 17 stdlib DLLs that `dotnet build` skips are regenerated, and a regression suite now runs against the committed DLL - [#40](https://github.com/flybot-sg/magic/issues/40).
- `&` applies its predicates on empty input, so `(s/keys* :req-un [...])` rejects an empty sequence like upstream does - [#41](https://github.com/flybot-sg/magic/issues/41).
- `*ns-load-mappings*` is defined in `clojure.core-clr`. The runtime dropped its C#-side intern in 2020, which left the source uncompilable and `add-ns-load-mapping` missing from the committed DLL - [#45](https://github.com/flybot-sg/magic/issues/45).

### Tooling
- `bb bootstrap` replaces `build-magic` / `build-bootstrap` / `build-magic-portable`: one task that re-bootstraps, deploys, and re-records `dll-sources.edn`, forwarding extra args to `nos`.
- `bb test` takes namespace args to run a subset.

### Docs
- New [`docs/deterministic-compilation.md`](docs/deterministic-compilation.md) explains the guarantees and the drift workflow - [#43](https://github.com/flybot-sg/magic/issues/43).

## v0.9.0 - 2026-07-08

Aligns MAGIC's tooling with the ClojureCLR ecosystem: `nos` reads `deps-clr.edn` like `cljr` does, and a ported library builds and tests from a small `magic.edn` instead of a hand-written `dotnet.clj`. Plus a compiler fix for hinted by-ref locals.

### Nostrand
- `nos` reads `deps-clr.edn` in place of `deps.edn` when present, matching `cljr`, so a repo can carry CLR-specific deps without touching the JVM `deps.edn`. Project-root only - [#35](https://github.com/flybot-sg/magic/issues/35).
- Built-in `nos build` / `nos test` tasks read an optional `magic.edn` (`:build` / `:test` option maps), so a ported library no longer needs a hand-written `dotnet.clj`. It states only what differs from the defaults and is validated against a spec; existing `dotnet.clj` projects keep working - [#36](https://github.com/flybot-sg/magic/issues/36).

### Compiler
- `by-ref` on a type-hinted local now compiles instead of erroring in analysis: `analyze-byref` looks through the `:tagged` hint node and carries the tag onto the local - [#34](https://github.com/flybot-sg/magic/issues/34).

### Docs
- New `docs/clr-dependency-files.md`: choosing between `deps-clr.edn` and a `:clr` alias for CLR deps.
- The porting guide, README, and Unity guide cover the `magic.edn` and `nos build` / `nos test` workflow.

## v0.8.0 - 2026-06-24

Compiler and runtime correctness fixes, plus CI coverage for the committed bootstrap binaries.

### Compiler
- Inherited interface properties resolve on an interface type hint: property resolution now walks `.GetInterfaces` like method resolution already did, so e.g. `(.Count ^System.Collections.IDictionary d)` compiles instead of failing to resolve - [#32](https://github.com/flybot-sg/magic/issues/32).
- `proxy-super` resolves its base type from the enclosing proxy when `this` is shadowed by a type-hinted local, instead of crashing the analyzer - [#9](https://github.com/flybot-sg/magic/issues/9).

### Runtime
- `Compiler.InvokeInitType` initializes each assembly's init type at most once. A stray re-init of an already-loaded namespace no longer re-runs its top-level forms (which reset `*load-paths*` and cascaded into sub-namespace reloads). Reloading an already-initialized, DLL-backed namespace via `:reload` is now a no-op; source reload and freshly recompiled DLLs are unaffected - [#3](https://github.com/flybot-sg/magic/issues/3).

### Magic.Unity
- `BootMagicRuntime` warns when a fork `Clojure.dll` is loaded but an expected bootstrap member is missing (the package scripts and `Clojure.dll` are mismatched MAGIC versions), instead of silently skipping the runtime bootstrap. It does not warn under ClojureCLR, so coexistence editors and hot-reload setups see nothing.
- Dropped the obsolete NuGet packaging from the package.

### Tooling
- `bb check-drift` now guards the bootstrap and compiler `.clj.dll` set that `refresh-stdlib` skips (`clojure.core`, the `core_*` helpers, `magic.*`, `mage`) via `magic-compiler/bootstrap-manifest.edn` source SHA256s. Editing a compiler or core source without rerunning `bb build-magic` + `bb build-bootstrap` now fails CI instead of shipping a stale committed binary.

### Docs
- Project documentation restructured and CLR porting/interop guides added.

## v0.7.0 - 2026-06-09

A second Unity package variant for projects that keep ClojureCLR as the editor runtime.

### Magic.Unity
- New `sg.flybot.magic.unity.dual` variant: the runtime `*.clj.dll` carry a `!UNITY_EDITOR` define constraint, so Unity excludes them from the editor and a coexistence project no longer logs the `Assembly is incompatible with the editor` lines on every domain reload. The default `sg.flybot.magic.unity` is unchanged and still runs MAGIC in editor Play mode - [#30](https://github.com/flybot-sg/magic/issues/30).
- New `docs/unity-integration.md` covers the consumer workflow and how to choose a variant.

### Tooling
- `bb gen-unity-dual` generates the dual variant from `magic-unity` (drift-checked by `bb check-drift`); `bb coexist-noise` reproduces the console noise in-repo via `unity-examples/magic-unity-coexist`. Example Unity projects moved under `unity-examples/`.

## v0.6.0 - 2026-06-07

ClojureCLR coexistence for Unity consumers that keep it as the editor runtime, plus IL2CPP workaround-selection fixes.

### Compiler
- `set!` on a hinted mutable deftype field emits a `castclass`, fixing unverifiable IL that IL2CPP's transpiler rejects - [#27](https://github.com/flybot-sg/magic/issues/27).

### Magic.Unity
- Coexistence: while a strong-named `Clojure.dll` is under `Assets`, fork `.clj.dll` plugins are excluded from the editor (and restored when it leaves), keeping ClojureCLR RT's `clojure.core.clj` probe away from fork assemblies - [#25](https://github.com/flybot-sg/magic/issues/25). Editor scripts compile against ClojureCLR's assembly in that state - [#24](https://github.com/flybot-sg/magic/issues/24).
- IL2CPP workaround signatures come from player compilation references instead of an editor AppDomain scan, keeping editor-only assemblies (e.g. `Mono.WebBrowser` on Windows) out of the signature pool - [#23](https://github.com/flybot-sg/magic/issues/23).
- The workaround resolver searches project-local player reference directories - [#26](https://github.com/flybot-sg/magic/issues/26).
- `csc.rsp` `-r:` references count as player references and are logged for build-log verification.
- README documents the benign coexistence console lines (`Assembly is incompatible with the editor`).

## v0.5.0 - 2026-06-04

Consumer quality-of-life fixes from the 0.4.0 rollout.

### Nostrand deps
- The git-dep cache root honours the `GITLIBS` env var (cloning under `$GITLIBS/nostrand/`), so CI can keep the cache inside the checkout and one variable relocates both the JVM and CLR caches; `~/.nostrand/gitlibs` stays the default when unset - [#17](https://github.com/flybot-sg/magic/issues/17).

### Tooling
- `run-clojure-tests` takes `:re`, a regex scoping the run to the namespaces it fully matches, so a consumer can skip suites loaded by its dependencies - [#19](https://github.com/flybot-sg/magic/issues/19).

### Stdlib
- Plain 1-arg `slurp` no longer prints the `(slurp f enc) is deprecated` warning on every call; `normalize-slurp-opts` aligned with ClojureCLR's CLJCLR-127 revert - [#18](https://github.com/flybot-sg/magic/issues/18).

### Docs
- Porting guide: CI caching section with the canonical `GITLIBS` block, `:clean? true` in the drop-in `dotnet.clj`, and `:re` usage with the `re-matches` full-match caveat.

## v0.4.0 - 2026-06-04

Native `deps.edn` resolution for nostrand, replacing `project.edn`, plus shared `dotnet.clj` build/test helpers - [#15](https://github.com/flybot-sg/magic/issues/15).

### Nostrand deps
- Nostrand resolves `deps.edn` natively at boot (alias merge, transitive git and local coords into `~/.nostrand/gitlibs`, `:override-deps`), so projects no longer need a `project.edn`. Private repos now authenticate through your git/SSH config rather than coordinate-level credentials. The `project.edn`-era providers (github, gitlab, maven, ipfs, nuget acquire) are removed; `mage`, `magic-compiler`, and `magic-unity-smoke` move onto `deps.edn`.
- `:nos/submodule-paths` derives a project's `:paths` from `.gitmodules`, so a submodule-vendored project no longer hand-maintains the list.

### Tooling
- `nostrand.tasks` provides shared `dotnet.clj` helpers (`production-flags`, `compile-project`, `run-clojure-tests`), so consumer projects stop restating the flag binding block and namespace lists.

### Docs
- New [`docs/porting-libraries-to-magic.md`](docs/porting-libraries-to-magic.md): porting an existing Clojure library to MAGIC, including the RCT-on-CLR workflow.

## v0.3.0 - 2026-06-01

Completes the Clojure 1.10 stdlib surface and unifies the compiler config behind `magic.flags`.

### Clojure 1.10 stdlib (the marked-1.10 port is now complete)
- `ex-message` / `ex-cause` added to `clojure.core` - Fix [nasser/magic#238](https://github.com/nasser/magic/issues/238)
- `symbol` arity-1 now converts a Var (qualified) or Keyword
- `tap>` / `add-tap` / `remove-tap` (the tap system) ported to `clojure.core`
- `read+string` ported to `clojure.core`, backed by string capture in `LineNumberingTextReader`
- `PrintWriter-on` ported to `clojure.core` - Closes [#8](https://github.com/flybot-sg/magic/issues/8)
- `Throwable->map` brought to the 1.10 shape: conditional `:message`/`:cause` and the `:phase` key; `StackTraceElement->vec` and the StackFrame print-method derive the class from the frame's declaring type - part of [#10](https://github.com/flybot-sg/magic/issues/10)
- `ex-triage` / `ex-str` ported to `clojure.main`; `repl-caught` rewired to the 1.10 `Throwable->map` -> `ex-triage` -> `ex-str` path - part of [#10](https://github.com/flybot-sg/magic/issues/10)
- `prepl` / `io-prepl` / `remote-prepl` ported to `clojure.core.server` - Closes [#10](https://github.com/flybot-sg/magic/issues/10)
- `renumbering-read` ported to `clojure.main`; `repl-read` rewired to it - Closes [#12](https://github.com/flybot-sg/magic/issues/12)
- `defprotocol :extend-via-metadata` dispatch implemented (direct defs -> fully-qualified-symbol metadata -> extend table) - Closes [#13](https://github.com/flybot-sg/magic/issues/13)

### Compiler
- `magic.flags` is now the single config surface: every compilation knob is a dynamic var there, and spells (`*lift-vars*`, `*lift-keywords*`, `*sparse-case*`) are flags too. Removed `magic.core/*spells*`, `bind-spells!`, the load-time global mutation, and the dead `magic.spells.protocols` spell; `active-spells` derives the spell fns from the flags - Fix [nasser/magic#233](https://github.com/nasser/magic/issues/233)
- `throw` of a `let`/`loop`-local introduced inside a `catch` now compiles (the thrown expression was recompiled with a stale captured compilers map) - Closes [#7](https://github.com/flybot-sg/magic/issues/7)

### Runtime
- `LineNumberingTextReader` captures read text for `read+string`
- `LispReader` `MetaReader` preserves an explicit `:line`/`:column`/`:source-span` instead of clobbering it with positional values (uses positional only as a default), matching JVM 1.10 and ClojureCLR - part of [#12](https://github.com/flybot-sg/magic/issues/12)
- `MethodImplCache` carries the protocol fn symbol needed for `:extend-via-metadata` dispatch - part of [#13](https://github.com/flybot-sg/magic/issues/13)

### Tooling
- `bb prepl-server` / `bb prepl-eval`: live runtime eval against a warm nostrand-hosted MAGIC runtime (a socket io-prepl), the runtime complement to `bb pipeline` - Closes [#11](https://github.com/flybot-sg/magic/issues/11)

### Deps & docs
- `deps.edn` switched to monorepo paths and `flybot-sg/clr.test.check`
- Component READMEs refreshed; hardcoded version pins dropped
- `magic-unity/package.json` metadata fixed and version synced from `version.edn`

## v0.2.0 - 2026-05-23

Bug-fix release. Three compiler and stdlib fixes.

### Compiler fixes
- Analyzer throws a clear "Unable to resolve type hint" error instead of silently dropping unresolvable hints and bottoming out at "no constructor with args [nil]" - Closes [#5](https://github.com/flybot-sg/magic/issues/5)

### Stdlib fixes
- Seed `*loaded-libs*` with `clojure.core` so `(:require [clojure.core :as core])` no longer re-loads core and cascades through every sub-namespace - Closes [#2](https://github.com/flybot-sg/magic/issues/2)
- `defn`/`defmacro` with a `:pre`/`:post` map no longer crash at def-eval (`sigs` skips the prepost conj; runtime asserts still fire). Same block fix: only strip `&form` `&env` when at least 2 params remain - Closes [#4](https://github.com/flybot-sg/magic/issues/4)

### Docs
- `CONTRIBUTING.md` adds conventions for issue filing, PR style, component labels, and commit messages

## v0.1.0 - 2026-05-22

First release of Flybot's MAGIC monorepo. Consolidates Ramsey Nasser's six MAGIC repos (`magic`, `mage`, `Clojure.Runtime`, `Magic.Runtime`, `nostrand`, `Magic.Unity`) into one tree with unified release tooling, plus `magic-unity-smoke`, a new IL2CPP regression project. Author and date history of all six upstream repos is preserved.

### Release & distribution (new)
- One-line `nos` install via `install/nos.sh` (curl + tar, requires `mono` runtime, no .NET SDK)
- `nos` CLI ships as a GitHub Releases tarball
- `magic-unity` UPM package consumed via git URL `?path=magic-unity#<tag>`; package renamed to `sg.flybot.magic.unity`
- Single `version.edn` source of truth: `Directory.Build.props` derives `<Version>` for every csproj, `nos version` reports unified component versions
- `bb verify-dist` pre-tag gate; `bb tag` reads `version.edn`, creates the annotated tag, and pushes it (the release workflow takes over from there)

### Compiler fixes (vs. nasser/magic upstream)
- `reify` against `System.Object` now compiles under IL2CPP
- `letfn` sets closed-over fields after allocating instances - Fix [nasser/magic#218](https://github.com/nasser/magic/issues/218)
- Instance methods on value types use `constrained.callvirt` - Fix [nasser/magic#225](https://github.com/nasser/magic/issues/225)
- `magic.api/eval` returns the last value from a top-level `do` - part of [nasser/magic#237](https://github.com/nasser/magic/issues/237)
- Vector literals preserve metadata - 2 failures in [nasser/magic#237](https://github.com/nasser/magic/issues/237)
- Fast call-site lambdas convert args before invoking - 3 errors in [nasser/magic#237](https://github.com/nasser/magic/issues/237)

### Stdlib fixes
- `clojure.datafy/datafy-ns` uses `Namespace.Name` instead of `.FullName` - Fix [nasser/magic#236](https://github.com/nasser/magic/issues/236)
- String and map `hasheq` match JVM Clojure - Fix [nasser/magic#239](https://github.com/nasser/magic/issues/239)
- `clojure.pprint` `emit-nl` drops the nullable `^String` hint that broke compilation

### Unity / IL2CPP
- New `magic-unity-smoke/` IL2CPP regression project on Unity `2022.3.62f3`
- Preserve EH boundary instructions during the unreachable-IL sweep (prevents method-body corruption)
- Unity 2022 compatibility: AssemblyDefinition leak fix, `link.xml` merge

### Tooling
- `bb` task runner with paired dev loops: `bb dev-compiler`, `bb dev-runtime`, `bb dev-callsites` (build + test + revert byproducts in one shot)
- `bb refresh-stdlib` with `magic-compiler/stdlib-manifest.edn` for SHA-tracked drift detection of stdlib `.clj.dll`s
- `bb pipeline '<form>'` walks a Clojure form through reader → AST → symbolic IL, dumping EDN per stage
- Bootstrap parameterized with `:spells [<sym> ...]` (any spell; symbols resolved at call time). `bb build-magic-portable` is a preset that applies `sparse-case` for hashing-semantics changes so `case` jump tables are not baked with stale hash values
- `MAGIC_DEBUG_LOAD` env var traces `load-one` decisions for namespace-resolution debugging
- Callsite `.g.cs` codegen output written in-tree under `magic-runtime/Magic.Runtime/Generated/`

### CI
- `.github/workflows/test.yml` runs `bb test` on PRs and develop/main pushes
- `.github/workflows/release.yml` builds and publishes the `nos` tarball to GitHub Releases on every `v*` tag push
- `bb check-drift` gate fails if generated callsite `.g.cs` or stdlib `.clj.dll`s are out of sync with source (PR check, also runnable locally)

### Repo
- All six upstream repos consolidated via `git-filter-repo` with full author/date history
- ClojureCLR fork embedded as `clojure-runtime/`; David Miller and ClojureCLR contributors appear in the GitHub contributors view
- Build-time NuGet packages and GitHub Actions bumped to current versions
