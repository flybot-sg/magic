# Zero-argument member access in MAGIC

How MAGIC resolves `(.foo x)`, `(.-foo x)`, `(. x (foo))` and `set!` on them, for targets with a known and an unknown compile-time type.

## Status

- Waiting on Q1 (lookup order). Steps 1-5 don't depend on it and can start.
- `integrated` hits no colliding name today, so no option changes its behaviour (from a survey of its committed code and probes of the same shapes; its test suites not run).

## Findings

### Current behaviour

| Form | JVM | ClojureCLR | MAGIC |
|---|---|---|---|
| `.foo`, type known | zero-arg method, else field | field → property → method, first match | property > field > method (last `merge` wins); none → compile error |
| `.foo`, type unknown | method, else field | field → property → method | `CallSiteZeroArityMember`: method > property > field (last match wins) |
| `.-foo`, type known | field only | field → property; none → runtime lookup, which calls methods | property > field, never a method |
| `.-foo`, type unknown | field only | same lookup as `.foo` | same call site as `.foo`; `-` ignored |
| `(. x (foo))` | method only | method only | method if found at compile time, else the zero-arity call site (reads fields and properties) |
| `set!`, type known | field; zero-arg method → "Invalid assignment target" | field → property; method → "Invalid assignment target" | property > field; method, missing member or untyped `.-foo` → emits nothing |
| `set!`, type unknown | field only | field → property | `CallSiteSetMember`: property > field |

- Interfaces: JVM's `getMethods()` includes inherited interface methods; ClojureCLR walks interfaces only for interface-typed targets; MAGIC walks them at compile time for every type, never at runtime.
- MAGIC filters neither static nor instance members on either path.
- Names: JVM and ClojureCLR munge member and `deftype` field names (`a-b` → `a_b`); MAGIC munges neither, so `.a_b` fails on MAGIC.
- Both CLR runtimes throw `AmbiguousMatchException` on a property redeclared with a different type in a subclass.
- tools.analyzer only parses (`:host-interop`, `:host-field`, `:host-call`); tools.analyzer.jvm resolves method first.
- v0.14.0 (`integrated`'s version) and `develop` behave the same on all these paths.

### Measured divergences

| Example | JVM | ClojureCLR | MAGIC known | MAGIC unknown |
|---|---|---|---|---|
| `(deftype T [a] I (a [_] "method"))`, `(. t a)` (CLJ-1363 test) | method | field | field | method |
| same, `(. t -a)` | field | field | field | **method** |
| `(defrecord R [count meta])`, `(.meta r)` | nil (method) | 20 | 20 | nil |
| same, `(.-meta r)` | 20 | 20 | 20 | **nil** |
| same, `(.count r)` | 2 (method) | 10 | 10 | 10 |
| `(defrecord K [Count Keys])`, `(.-Count ^K k)` | 1 | 1 | **2** (`ICollection.Count`) | 1 |
| same, `(= (->K 1 2) (->K 1 2))` | true | true | **false** | |
| base property that throws, subclass field of the same name (Unity shape), `.rigidbody` | n/a | field | throws | throws |
| C#: base field `foo`, subclass method `foo()` | (Java same-class: method) | field | field | method |
| C#: base method `baz()`, subclass property `baz` | n/a | property | property | method |
| C#: base field `bar`, subclass property `bar` | n/a | field | property | property |
| `(.-M x)`, `M` only a method | error | method | compile error | method |
| `(. x (f))`, `f` only a field | error | error | field value | field value |
| `(set! (.M x) v)`, `M` a method | compile error | compile error | silent no-op (`InvalidProgramException` if value used) | runtime error |
| `(set! (.-f x) v)` | sets | sets | sets | **silent no-op** |
| `(.S x)`, `S` static | error | error | `InvalidProgramException` | `IndexOutOfRangeException` |
| explicit interface implementation, through the class type | n/a | error | works | error |
| `(.a_b u)`, `deftype` field `a-b` | works | works | error | error |

Probe scripts (temporary scratchpad; copy into tests before it's cleared): `/private/tmp/claude-501/s/449285264136/scratchpad/za` (CLR) and `/private/tmp/claude-501/s/449285264136/scratchpad/zj` (JVM).

### Where collisions arise

- C# rejects same-named field/property/method in one type, so C#-authored clashes need a subclass hiding an inherited member. The CLR allows same-type clashes, and Clojure types produce them (`deftype` field `pm` + protocol method `pm`).
- Unity 2022.3.62f3 `Component` declares obsolete properties `camera`, `rigidbody`, `renderer`, `collider`, `light`, `audio`, `animation` and six more; `rigidbody`'s getter throws `NotSupportedException` (others unchecked). MonoBehaviour fields commonly reuse these names; MAGIC returns the throwing property on both paths.
- Records: fields named `meta`, `count`, `seq` collide with record methods on JVM. On MAGIC, fields named `Count`, `Keys`, `Values`, `IsReadOnly`, `IsFixedSize`, `IsSynchronized`, `SyncRoot` lose to `ICollection`/`IDictionary` properties, breaking record equality (`magic-compiler/src/stdlib/clojure/core_deftype.clj:229`).

### History

- JVM: method before field is the original rule (`Compiler.java:984`). CLJ-872 (595d0f7a) added `-foo`; CLJ-1363 (5fda6cb2) made reflective `.-` field-only.
- ClojureCLR: field → property → method since the port, no recorded rationale. Its CLJ-872 port (c37469bc) skips methods only at compile time.
- MAGIC compile time: property-wins merge since 38bd0145 (2017); 471a7b45 dropped the static/instance filter; 8c9a0d7e (v0.10.0+) added the interface walk for properties, inferred to be what broke `Count`/`Keys` record equality.
- MAGIC runtime: started field → property → method (bfc50165, same as ClojureCLR); 05e5705d ("Refactor, implementation clean up") made the last match win, inferred accidental. Legacy `Dispatch` (unused by default) keeps the original order.

### What `integrated` relies on

- Zero-arg methods on known types (Clojure interfaces, .NET types).
- Properties on known types (`.Message ^Exception`, `.Ticks`, `.Length`, `.Current`) and on unknown types in `:cljr` branches only (`hjd/prop` `utils.cljc:28-34`, `clr.test.check` `random.clj:244`).
- `deftype` fields: `.-f` on hinted targets (editscript `Coord`/`HeapNode`, test.check `RoseTree`); `.f` on untyped targets in shared code (poker-utils `onmap.cljc:121,125,183`, `combination.cljc:39`). poker-utils' `rm-access-test` expects `(.rm om)` to throw when `rm` is missing.
- `set!` on a mutable field from inside its own type (loop-frame `subscribe.clj:11-12`).
- Latent: fun-map's `(.a_val_pair o)` is `:clj`-only and would fail on MAGIC if shared. The Unity Editor can run the same source on ClojureCLR (non-default), so one codebase meets three lookup orders.

## Open questions

- **Q1. Lookup order.** Options:
  - A. Keep current orders, fix only steps 1-4. Leaves the known/unknown split, the Unity clash and record equality.
  - B. ClojureCLR: `.foo` field > property > method; `.-foo` field > property. Matches ClojureCLR; differs from JVM on field/method clashes (`(. t a)`, `(.meta r)`).
  - C. JVM for field vs method, ClojureCLR for properties: `.foo` method > field > property; `.-foo` field > property; `set!` rejects a name that has a method. Matches JVM except records' `count`/`seq` (private interface methods on MAGIC); differs from ClojureCLR on field/method clashes.
  - D. Most-derived declaring type wins (C# hiding), tie-break within one type. No reference implementation; hardest to explain.

  B and C both fix the Unity clash and record equality and cost the same. Suggested: C (JVM server and MAGIC devices are the permanent pairing; CLJ-1363 is deliberate and tested; ClojureCLR's order has no recorded rationale), B as fallback if ClojureCLR-Editor parity matters more. Not decided.
- **Q2. Interface walk for class-typed targets.** Keep it on both paths (ranked below class members), or restrict it to interface-typed targets like ClojureCLR. Decides whether explicit interface implementations resolve through the class type.
- **Q3. Munging.** In scope here, or a separate issue? Munging `deftype` field names changes generated type layouts.

## Sketch

- One resolver in `Magic.Runtime`, called by `analyze-host-interop`/`analyze-host-field` at compile time and by the call sites at runtime, so both paths agree by construction. Parameters: name, instance or static, and whether methods are allowed (`.foo`) or not (`.-foo`, `set!`).
- Enumerate `GetFields`/`GetProperties`/`GetMethods` and filter: Mono's `TypeBuilder` (compile time, inside `deftype` bodies) doesn't support `GetProperty(name)`.
- Order supplied by Q1; interface members per Q2.
- Runtime changes reach already-compiled DLLs once Unity's `Magic.Runtime.dll` updates; compile-time changes reach consumers on their next `nos build`. Ship both in one release so the paths can't disagree in `integrated`.

## Steps

Independent of Q1:

1. **`set!` silently compiles to nothing for some targets.** `magic-compiler/src/magic/core.clj:1280` (`set!-compiler`), `magic-compiler/src/magic/analyzer/typed_passes.clj:343` (`typed-pass*` stores analysis errors as `:error` nodes). Compile `:error` targets so the analyzer's error surfaces; raise "Invalid assignment target" for `:instance-method`/`:static-method`; add a `:dynamic-field` case (field/property only).
2. **Untyped `.-foo` calls methods.** `core.clj:872` (`dynamic-field-compiler` reuses `CallSiteZeroArityMember`). Use a field/property-only call site.
3. **`(. x (foo))` reads fields and properties.** `core.clj:768` (`callsite-instance-method-types` index 0 is `CallSiteZeroArityMember`). Use a method-only zero-arg call site.
4. **Static members match instance access, and instance methods match static access.** `magic-compiler/src/magic/analyzer/analyze_host_forms.clj:162-167` (`GetMethods()` without flags), `magic-runtime/Magic.Runtime/Callsite.cs:244-258` (default binding flags). Filter by instance/static on both paths.
5. **Blast radius of Q1 unmeasured.** Temporarily log every compile-time site where more than one member kind matches, during a bootstrap and an `integrated` build; feed the list into Q1.

After Q1:

6. **Compile-time and runtime orders differ; record equality breaks on `Count`/`Keys` fields; Unity field clash.** `analyze_host_forms.clj:84-92` (`.-foo`), `:168-179` (`.foo`); `Callsite.cs:201-213` (`CallSiteSetMember`), `:244-258` (`CallSiteZeroArityMember`); `Dispatch.cs:26-63` (legacy). Replace with the shared resolver from the sketch.
7. **(If C) records' `.count` still differs from JVM.** MAGIC implements record `count`/`seq`/… as private interface methods. Decide whether to make them public; otherwise document the residual divergence.
8. **Regression tests.** One test per divergence-table row, in `magic-compiler/test/magic/test/interop.clj` (known type) and `dynamic.clj` (unknown type). C# shapes need a test assembly or BCL types with the same shape. Both files carry uncommitted edits.
9. **Docs.** Record the chosen order in `docs/clojure-divergences.md`.
