# Zero-argument member access in MAGIC

How MAGIC resolves `(.foo x)`, `(.-foo x)`, `(. x (foo))` and `set!` on them.
Findings, measured divergences, history, `integrated`'s usage and the options: [zero-argument-member-access-record.md](zero-argument-member-access-record.md) (§ numbers below refer to it).

## Decisions

- **Lookup order (option C in §7), provisional. Each form picks the same member whether or not the target's type is known at compile time; only `set!`'s method check needs a known type:**
  - `.foo`: method > field > property.
  - `.-foo`: field > property, never a method.
  - `(. x (foo))`: method only.
  - `set!`: resolve the target as its form reads. A `.foo` or `(. x foo)` target resolves as `.foo` and, with a known type, is invalid if that lands on a zero-arg method, as on JVM; a `.-foo` target resolves as `.-foo`, so it sets the field even when a same-named method exists, also as on JVM.
    JVM checks interface and protocol methods too: `(set! (. this a) v)` in a `deftype` with field `a` implementing `(definterface I (a []))` fails with "Invalid assignment target", and so does a protocol method `a`.
    MAGIC and ClojureCLR write the field there today, so this is a behaviour change; step 0 found no such site.
    Untyped, `set!` writes field > property and ignores methods, as JVM writes the field (`Reflector.setInstanceField`) and as `CallSiteSetMember` already does. JVM writes only fields; the property is ClojureCLR's rule, since JVM has no properties.
  - Why: the JVM server and MAGIC devices are the permanent pairing for shared code; JVM's rule is deliberate and tested (CLJ-1363), while ClojureCLR's field-first order has no recorded rationale. Field before property fixes the Unity field clash (§4) but gets the reverse shape (subclass property hiding a base field) wrong. Taken before step 0 measured the blast radius.
- **Interfaces are searched on both paths, ranked after the class's own members within a member kind.** Kind decides first, so an interface method beats a class field, as on JVM; class before interface only breaks ties within one kind.
  Explicit interface implementations keep resolving through the class type, now at runtime too (§6.6). Class fields beat interface properties by kind, which fixes record `Count`/`Keys` equality (§4).
  Kind-first is required, not just tidier: inside a `deftype`'s own method bodies the analyzer sees only the interface method, since the type's own methods aren't visible until the type is built (measured, see the Appendix). Class-first would pick the field there, so `(set! (. this a) v)` would silently write it, and `(. this a)` would resolve differently inside and outside the type. Kind-first gives the interface method in both places.
  Outside the body, MAGIC emits protocol and `definterface` implementations as public class methods, and only the explicit ones (`clojure.lang.Counted.count`, …) are private. Step 0's multi-kind sites are all same-kind, so neither ranking moves them.
- **`set!` inside a `deftype` needs no separate check.** `deftype-set!-compiler` (`core.clj:2261`) doesn't resolve names: it takes only targets the analyzer already resolved to one of the type's own fields, on any instance of the type (step 11).
  Once step 6 ranks methods first, a `(. this foo)` that also names an interface method resolves to the method and falls through to the generic `set!-compiler`, which step 1 makes raise "Invalid assignment target". Until step 6 the analyzer resolves it to the field and `set!` writes it.
  This matches JVM, which runs the same method check on `this`: JVM `Compiler.java:984-992` treats `(. this foo)` as a field only when `getMethods` finds no zero-arg method with the munged name. For loop-frame's `(set! (. this last-result) …)` it finds no `last_result`, so it writes the field.
  The bare form `(set! foo v)` targets the local binding and skips member lookup, on JVM and MAGIC alike. loop-frame's `reaction` implements only `IDeref`, so it has no member named `last-result`/`last-data` besides the fields and is unaffected.
- **Munging is out of scope.** It changes generated type layouts and is independent of lookup order; `integrated` writes no munged names on CLR branches.
- **Expect paired DLL refreshes** ([bootstrap.md](docs/bootstrap.md)), Unity's `Magic.Runtime.dll` included: a committed `.clj.dll` that emits a new call site needs the runtime that defines it.
  New call-site types are additive, so no bridge round, unless an old one is removed or changes signature.
  No build in step 0 has an untyped `.-foo`, so no generated call site uses step 2's new class. Step 3's is in every DLL that defines a macro.
  The compiler still references it: `magic.core.clj.dll` holds each call-site class it names as a type reference (`CallSiteZeroArityMember`, `CallSiteSetMember`), so every `magic.core.clj.dll`, Unity's Editor copy included, needs a `Magic.Runtime.dll` that defines the new class.

## Sketch

- One resolver in `Magic.Runtime` (§7, cost), parameterised by name, instance or static, and whether methods are allowed (`.foo`) or not (`.-foo`). It applies the order above by member kind, class members before interface members within a kind. `set!` calls the resolution its target form uses and, with a known type, rejects a method result; untyped, it allows no methods.
- Ship the compile-time and runtime changes in one release, so the two paths can't disagree in `integrated`.

## Steps

0. **Done: no compile-time site changes under C.**
   - Logged the bootstrap 48, the rest of the stdlib, nostrand's namespaces and `integrated`'s `:build` (HEAD 3d576976, 216 DLLs), compiled into `magic-compiler/target/step0/out/`.
   - 158 log lines match more than one kind (at most 158 sites: a form analysed twice is logged twice). Each is a class member plus the same-kind interface member it implements (`Volatile.deref`/`IDeref.deref`), where the class wins today and under C.
   - No site matches a field together with a method or property, so no `set!` target has a zero-arg method. That rests on the analyzer log: the `set!-compiler` wrapper never sees `set!` on a type's own fields inside its body, which `deftype-set!-compiler` handles.
   - List: [zero-argument-member-access-step0.edn](zero-argument-member-access-step0.edn). Harness (wraps the passes and `set!-compiler` through var watches, no tracked edits): `magic-compiler/target/step0/harness.clj`; rerun after step 6 with `run-*.clj` beside it.
   - The harness ranks kind-first and rejects a method only for a `.foo` `set!` target; rerun with it, the result is unchanged. `check.clj` beside it covers the §2 shapes with expected results. It doesn't wrap `deftype-set!-compiler`, so a `set!` on a type's own field inside its body shows up only as its `.foo` read.
   - Not covered: untyped sites resolve at runtime (365 across the four builds, §5 lists `integrated`'s), and the test suite.
1. **Done, on `develop`: `set!` silently compiled to nothing for some targets** (§6.4).
   - Steps 4 and 6 rely on it: a method target now raises "Invalid assignment target", and a target the analyzer couldn't resolve raises its error.
   - Left for step 6: an untyped `set!` still writes property > field (`CallSiteSetMember`).
   - Tests: `set!-invalid-target` (`interop.clj`), `dynamic-field-set` and `dynamic-set-skips-same-named-method` (`dynamic.clj`).
2. **Done: untyped `.-foo` called methods** (§6.2).
   - Done: `dynamic-field-compiler` (`core.clj`) uses a new call site, `CallSiteFieldOrProperty` (`Callsite.cs`): a field, else a property, never a method. Step 6 applies to this class too.
   - Reads only. `set!` on an untyped `.-foo` keeps `CallSiteSetMember` until step 6.
   - The `*legacy-dynamic-callsites*` branch stays on `Dispatch.InvokeZeroArityMember`, so it still calls methods (step 6).
   - Done: Unity's IL2CPP pass (`GenerateGenericWorkaroundMethods.cs`) finds call sites by class name, so it now handles the new class too. Compiled against Unity's DLLs, not run through an IL2CPP build. Step 3's new call site needs the same check.
   - Tests (`dynamic.clj`): `dynamic-field-read-skips-same-named-method`, `dynamic-field-reads-property`, `dynamic-field-read-without-field-or-property` (method-only, missing, null target). Field > property was checked once with a throwaway C# assembly; its permanent test is step 8.
3. **Done: `(. x (foo))` read fields and properties** (§6.3).
   - Done: slot 0 of `callsite-instance-method-types` (`core.clj`) is a new call site, `CallsiteInstanceMethod00` (`Callsite.cs`), which only calls a zero-arg method. Step 6 applies to this class too.
   - With a known type and no such method it still compiles and throws at run time, as a call with arguments does.
   - The `*legacy-dynamic-callsites*` branch already called only methods.
   - Unity's IL2CPP pass needs no change: it matches the `CallsiteInstanceMethod` prefix and reads the arity from `Invoke`. Not run through an IL2CPP build.
   - Counted the sites that reach it over the bootstrap 48, the rest of the stdlib and nostrand's namespaces: 167 (94, 72 and 1), all real methods (`setMacro`, `Flush`, `GetMethod`), so none changes. Harness: `call-harness.clj` with `run-call-*.clj` (`magic-compiler/target/step0/`). `integrated`'s `:build` (HEAD 8016c463ac, 216 DLLs) has 13, all `setMacro`; counting the call sites in its built DLLs gives the same 13.
   - `defmacro` expands to `(. (var x) (setMacro))`, so every `.clj.dll` that defines a macro references the new class, the stdlib in `magic-unity/Runtime/magic/` included.
   - Tests (`dynamic.clj`): `zero-arity-method-call`, `zero-arity-method-call-without-method` (property-only and field-only, known and unknown type; missing; null target).
4. **Done: compile time didn't separate static and instance methods** (§6.5).
   - Done: `analyze-host-interop` and `analyze-host-call` (`analyze_host_forms.clj`) match only static methods for a static target and only instance methods, interfaces' included, for an instance target. So does `(Type/foo)` on a type defined in the same form.
   - A static call is a compile error when no static method has that name, or when it has no arguments and no zero-arg overload. Otherwise an unresolved overload stays dynamic, now also when the only static method takes another number of arguments: `(String/IsNullOrEmpty "a" "b")` ignored `"b"`, now it throws.
   - An instance call with an argument list still compiles and throws at run time, as in step 3.
   - `clojure.string.clj.dll` changed too: without the static `Regex.Split`, `(.Split re s limit)` in `split` resolves at compile time.
   - `integrated`'s `:build` (HEAD 8016c463ac, 216 DLLs) is byte-identical with and without this step.
   - The run-time call sites, such as `(.IsNullOrEmpty "abc" "x")` and `(Object/Equals 1)`, are step 5.
   - Tests (`interop.clj`): `static-target-without-static-method`, `instance-target-with-only-static-method`, `static-method-with-wrong-argument-count`, `static-and-instance-methods-resolve`.
5. **Done: runtime didn't separate static and instance members** (§6.5).
   - Done: `CallSiteSetMember`, `CallSiteZeroArityMember`, `CallsiteInstanceMethod00` and `CallSiteFieldOrProperty` (`Callsite.cs`) look up instance members only, and `Dispatch.BindToMethod` applies its `bindingFlags`. A static member through an instance throws the call site's "Could not …" `ArgumentException`.
   - Breaking: `(.Empty (identity "x"))` read the static field and `set!` wrote it; both now throw.
   - The generated `CallsiteStaticMethodNN` classes call the new `Dispatch.BindToStaticMethod`, which binds the type's own static methods, then each base type's. `FlattenHierarchy` also returns the methods a subclass hides, so a call that needs a conversion became ambiguous.
   - Overloaded static methods inherited from a base type now resolve at run time: `(UTF8Encoding/GetEncoding (identity "utf-8"))` threw.
   - A static member that hides a base type's instance member no longer blocks it: the instance member is used, as at compile time.
   - `InvokeInstanceMethod` and `InvokeStaticMethod`, used by the legacy branch and by calls with too many arguments for a call site, changed too; `SetMember` and `InvokeZeroArityMember` still match static members until step 6.
   - `integrated`'s `:build` DLLs from step 0 have 65 untyped member sites, none naming a static member (`DayOfYear`, `AddDays`, `rm`, `assoc`, …), and no dynamic static call.
   - Inherited and hidden members were checked before and after with a throwaway C# assembly; permanent tests for those shapes are step 8.
   - Tests (`dynamic.clj`): `dynamic-target-without-matching-kind-of-member`, `dynamic-instance-members`, `dynamic-static-method-call`.
6. **Compile-time and runtime orders differ** (§6.1). Replace `analyze_host_forms.clj:88-96` (`.-foo`) and `:173-184` (`.foo`), `Callsite.cs:201-213` (`CallSiteSetMember`) and `:244-258` (`CallSiteZeroArityMember`), and `magic-runtime/Magic.Runtime/Dispatch.cs:26-63` (legacy) with the shared resolver.
   - Test: inside a `deftype` with field `^:unsynchronized-mutable a` and a same-named interface method, `(set! (. this a) v)` errors, and `(set! a v)` and `(set! (.-a this) v)` write the field; the same with a protocol method `a`. Needs step 1's raise.
   - The resolver should skip properties with no public getter (for reads) or with index parameters. Today an untyped `.foo` or `.-foo` throws `NullReferenceException` on a write-only property and `TargetInvocationException` on an indexed one (`(.-Chars (identity "abc"))`), instead of the call site's "Could not …" error.
   - Legacy entry points in `Dispatch.cs`: keep them, and move `SetMember` and `InvokeZeroArityMember` onto the resolver.
     - `InvokeInstanceMethod` and `InvokeStaticMethod` can't be deleted: untyped calls with more arguments than the generated call sites cover (19) use them by default (`fallback-dynamic-method-compiler`, `core.clj`).
     - `SetMember`, `InvokeZeroArityMember` and `InvokeConstructor` run only when `*legacy-dynamic-callsites*` (`magic-compiler/src/magic/flags.clj:22`, default false) is bound true. Nothing in the repo or `integrated`'s `magic.edn` binds it. Deleting them, the flag and its branches in `core.clj` is a separate cleanup.
     - No committed `.clj.dll` calls any of the five (byte search).
     - The legacy branch compiles `.-foo` to `InvokeZeroArityMember` too, so it can't tell `.foo` from `.-foo`.
7. **Records' `.count` differs from JVM.**
   - Known type: `.count` on a record with a `count` field returns the field, because the merge order puts the field over the interface method.
   - Unknown type: `.count` throws on every record, `count` field or not: `(.count (identity (->R2 1)))` gives `ArgumentException` (ClojureCLR 1). Record `count`, `cons` and `assoc` are private explicit implementations (`clojure.lang.Counted.count`, …), and the runtime doesn't search interfaces; `seq`, `meta`, `empty` and `equiv` are public.
   - Kind-first ranking plus the runtime interface search makes the interface method win on both paths, as on JVM, so making them public shouldn't be needed. Test `(defrecord R [count meta])`, known and unknown type (§2), and untyped `.count` on a record without a `count` field.
   - It also fixes `ICollection.Count` on such a record: `get_Count` (`core_deftype.clj:256`) calls `(.count this#)`, which returns the field today. Test `(.Count ^System.Collections.ICollection (->R 10 20))` is 2.
8. **Regression tests for the order.** One test per §2 row not already covered by steps 1-5, in `magic-compiler/test/magic/test/interop.clj` (known type) and `dynamic.clj` (unknown type); C# shapes need a test assembly or BCL types with the same shape. The original probe scripts are gone, so rewrite the C# shapes from the §2 table, which has their results.
9. **Docs.** Record the order in `docs/clojure-divergences.md`.
   - Update its `(set! (. this a) 2)` row and the paragraph on `(. this a)` ("Which members `set!` writes, and how it rounds"): they say MAGIC writes the field, and step 6 makes it a compile error, as on JVM.
10. **The reverse shape resolves to the base field** (§2, base field `bar` / subclass property `bar`). After C lands, decide whether the more-derived declaration should win between a field and a property, with field-first when both are declared on the same type.
11. **Done, on `develop`: `set!` inside a `deftype` wrote `this` when the target was another instance of the type** (§6.7).
    - Not fixed: the bare `(fn [] (set! n v))` in a method. Tracked in #311.
12. **Unity's `Magic.Runtime.dll` is stale, so this branch's Unity package is broken until it is refreshed.** Do this last, before merging.
    - It lacks `CallSiteFieldOrProperty` (step 2), which the Editor's `magic.core.clj.dll` references, and `CallsiteInstanceMethod00` (step 3), which the stdlib in `magic-unity/Runtime/magic/` references. So players fail too, not just the Editor compiler.
    - Refresh it as in `CLAUDE.md`, "Paired bootstrap refresh".
    - Then run `unity-examples/magic-unity-smoke` through IL2CPP. No step has had an IL2CPP build, and step 6 may add delegates over interface types.

## Follow-ups

Bugs found on the way that no step covers.

- **An unresolved call on a value type gives invalid IL.** `(. 5 (Nope))` and `(. (Guid/Empty) (NewGuid))` throw `InvalidProgramException` instead of the "Could not invoke …" `ArgumentException`: `cached-dynamic-instance-method-compiler` (`core.clj`) doesn't box the target. With the type unknown the target is already boxed, so the call site is reached.
- **A static call with the wrong number of arguments gives invalid IL when the type is defined in the same form**, such as `(let [] (defrecord R [x]) (R/Equals 1))`. The `:maybe-host-form` branch of `analyze-host-call` (`analyze_host_forms.clj`) takes the first static method with the name and ignores the arguments.
- **Inherited static members don't resolve in every spelling** (older than this branch). `(. System.Text.UTF8Encoding (GetEncodings))` works, but `(System.Text.UTF8Encoding/GetEncodings)` and `System.Text.UTF8Encoding/UTF8` are compile errors. ClojureCLR accepts both, and JVM accepts an inherited static method.
  `analyze-host-interop` and `analyze-host-field` (`analyze_host_forms.clj`) don't look at base types for a static target; `analyze-host-call` does, through `get-methods`.
  Open: fix it in step 6's resolver, or separately?
- **The static method picked for a type defined in the same form may not be stable** (from reading the code, not reproduced). The same `:maybe-host-form` branch takes the `first` of `get-methods`, which returns a set, so with overloads the order isn't guaranteed. Matching on the arguments fixes this too.

## Appendix

### The type's own methods are invisible inside its method bodies

The Interfaces decision says kind-first is required because the analyzer can't see a `deftype`'s own methods while it analyzes that type's method bodies.
This was measured, not assumed: `(definterface IA (a []))`, `(deftype T7 [^:unsynchronized-mutable a] IA (a [this] (. this a)))`, then `(. ^T7 (T7. 1) a)`, logging the method `analyze-host-interop` itself finds.
That method stays on the node as `:method` even when the field wins `:op`.

| Site | Target type object | Method the analyzer finds |
|---|---|---|
| `(. this a)` inside `T7`'s body | `TypeBuilder` | `user.IA.a` only |
| `(. ^T7 (T7. 1) a)` outside | `RuntimeType` | `user.T7.a` |

Inside the body the type is still a `TypeBuilder` and its own `a` isn't on it yet.
So class-first would rank the field ahead of `IA.a` inside the body and the method ahead of the field outside; kind-first picks a method in both places.
Without this, kind-first still stands on JVM parity.

Probe: `magic-compiler/target/step0/check-typebuilder.clj`, run from `magic-compiler/` with `mono ../nostrand/bin/Release/net48/NostrandMain.exe clojure.core/load-file target/step0/check-typebuilder.clj`.
