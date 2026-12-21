# Follow-ups from the `classForName` port

PR #267, branch `refactor/class-for-name-clojureclr`, on `fix/future-cancel-interrupt` (#260, #261).

## Before merging

**#267 is stacked on `fix/future-cancel-interrupt`.**
Once #260 and #261 merge, rebase #267 onto develop, or let GitHub retarget it.
Expect `CHANGELOG.md` conflicts: #267's Runtime entries follow #258's and #259's.

**`util/unloaded-dll-hint` no longer reads `*load-paths*`, only `CLOJURE_LOAD_PATH`.**
`magic-compiler/src/magic/analyzer/util.clj:8`. nos sets the variable to its load-path roots; `*load-paths*` adds only nos's own directories.
Inferred, not tested outside nos.

## To verify: the `desugar-host-expr` reorder

**`desugar-host-expr` resolved the namespace part of every qualified symbol as a type.**
`magic-compiler/src/magic/analyzer.clj:15`: it called `types/resolve` on `clojure.core` in `clojure.core/map`
before checking `resolve-ns`, so the costlier miss made `bb test` take 12m19s and `bb dev-compiler` 8m47s.
The fix checks `resolve-ns` first.
Both checks are side-effect-free and must both pass, so the order changes no result.
After it: `bb test` 2m14s, `bb dev-compiler` 2m23s; misses while requiring `magic.test.string` drop from 5,518 to 66.
Unmeasured: a full pre-port local `bb test`.
The measured baseline is six test namespaces (`literals` to `numbers`): 70 s pre-port, 535 s with the slow version.
Next: review the reorder.

Lesson: time a restored compiler only after rebuilding nostrand.
`nostrand/bin` copies `nostrand/references` only when nostrand is rebuilt,
e.g. after restoring the committed DLLs, run `bb build-runtime` or `bin` still runs the new compiler.

## To verify: where the port differs from upstream

**Everything else in the `classForName` region of `RT.cs` and `IsCompiling` is byte-identical to upstream.**

- `RT.cs:3890`: the Mono-only short-name scan is removed, so a bare unimported name resolves on no runtime.
- `RT.cs:3698`: `#if !NETFRAMEWORK` around the `DependencyContext` block,
  and `Clojure.csproj` references `Microsoft.Extensions.DependencyModel` only outside .NET Framework.
  Next: propose it upstream; the same change sits uncommitted in `~/gh-repos/clojure-clr`.
- `clojure-runtime/Clojure/Lib/ClrTypeSpec2.cs:907`: `Compiler.maybeSpecialTag` instead of `HostExpr.maybeSpecialTag`,
  since our fork moved that method (`// moved here from HostExpr --nasser`); its body is identical.
  `using clojure.lang.CljCompiler.Ast;` is removed: that namespace doesn't exist here.
- `clojure-runtime/Clojure/CljCompiler/Compiler.cs:45`: `RegisterDuplicateType` is `public`, not `internal`,
  because MAGIC's compiler calls it from another assembly.
- `Compiler.cs:244` and `Compiler.cs:1544`: `CompilerActiveVar` and `IsCompiling` are uncommented, since upstream's region needs them.
- `clojure-runtime/Csharp.Tests/TypeNameTests2/TypeNameResolvingTests2.cs:38`: the fixture drops `RT.Init()`,
  which in MAGIC needs `clojure.core` loaded; the tests only need `Namespace` and `RT.CurrentNSVar`.
  The test project targets only net10.0.
- Not ported: upstream's `ClrTypeSpec.cs` (namespace `clojure.lang.TypeName`) and its `TypeNameTests`.
  Upstream's runtime no longer uses it, only its tests do.
- The generic test uses `List`1[clojure.lang.Keyword[]]`, not a generic over an eval'd `deftype`,
  because of "`types/resolve` re-resolves a `Type` through its `FullName`" below.

## Bind `CompilerActiveVar` as upstream does

**MAGIC never binds `CompilerActiveVar`, so `IsCompiling` is always `false`.**
`Compiler.cs:244`.
Upstream binds it `true` in `Compiler.Compile` (ahead-of-time compile of a file)
and `false` in `load` and `DoSeparateEval`, so namespaces loaded during a compile count as eval.
Harmless on net48 (nostrand, Unity today), where the duplicate-type registry ignores it.
On net10.0 (a CoreCLR host such as Unity 7),
types defined during an ahead-of-time compile go to a separate map consulted only while compiling.
Next, before moving to CoreCLR:
- bind `true` in `magic.api`'s file-compiling entry points, `magic-compiler/src/magic/api.clj:250` (`compile-file`) and `:342` (`compile-namespace`);
- bind `false` in the fork's `Compiler.load`, `Compiler.cs:1904`.

## Bug: `types/resolve` re-resolves a `Type` through its `FullName`

**A type whose name embeds a dynamic assembly does not round-trip.**
`magic-compiler/src/magic/analyzer/types.clj:94`: the `(instance? Type t)` branch recurs on `(.FullName t)`.
`List<user.GenericArg>` for an eval'd `deftype` is named `System.Collections.Generic.List`1[[user.GenericArg, eval, ...]]`,
and loading assembly `eval` by name fails.
- Repro: eval `(deftype GenericArg [x])`, then in a fresh module eval
  `(.Count (new System.Collections.Generic.List`1[user.GenericArg]))`.
  Throws `NullReferenceException` in `analyze-host-interop`;
  `(new ...)` alone throws `FileNotFoundException: Could not load the file 'eval'`.
- The first lookup of the string succeeds and returns a working type; only the round trip fails.
- Predates the port: `FindType` could not resolve the string at all.

Next: return a `Type` as-is when its name does not round-trip.

## Bug: an unresolved class in a constructor or static call fails with an internal error

**`(Stopwatch.)` and `(Stopwatch/StartNew)`, with no import, don't report a missing type.**
They throw `ArgumentException: Could not invoke zero arity member GetConstructors on target null`
and `No compiler for :maybe-host-form`;
a type hint gets `Unable to resolve type hint Stopwatch while analyzing form s`.
Predates the port: same on `fix/future-cancel-interrupt`.
`bare-type-name-resolves-only-through-imports` (`magic-compiler/test/magic/test/errors.clj`) pins both messages.
Next: report a missing type, as for a hint, and update those two assertions.

## Bug (upstream): `classForName` throws on an unloadable assembly name

**`RT.classForName("Foo, NoSuchAsm")` throws `FileNotFoundException` instead of returning null.**
So does `RT.classForName("System.Collections.Generic.List`1[[System.String, NoSuchAsm]]")` (confirmed under Mono).
`ClrTypeSpec2.cs:819` and `:948` resolve assemblies with a bare `Assembly.Load`;
CLJCLR-197 catches exceptions from parsing, not from this resolve.
The code is upstream's.
Next: report it upstream.

## Flaky `test-show-pipeline-sections-filters-dumps`

**A repeated local `bb test` reuses the previous run's temp directory.**
`magic-compiler/test/magic/test/common.clj:39`: `temp-dir` names its directory with `gensym`,
whose sequence is the same on every full run, so the test finds a stale `pipeline-ast.edn`.
Passes alone and on a fresh CI machine. Not caused by the port.
Next: name the directory with `(System.IO.Path/GetRandomFileName)`.
Tests are compiled from source on every run, so it needs no DLL refresh.
