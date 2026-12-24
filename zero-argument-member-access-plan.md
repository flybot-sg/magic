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
  No build in step 0 has an untyped `.-foo`, so no generated call site uses step 2's new class; `(. x (foo))` (step 3) wasn't counted.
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
1. **Done: `set!` silently compiles to nothing for some targets** (§6.4).
   - Done: an `:error` target (a member the analyzer couldn't find) is compiled, so `error-compiler` throws the analyzer's "Could not find …" error, as a read does. `.foo`, `.-foo` and static targets.
   - Done: a local that isn't a `deftype`'s mutable field raises "Cannot assign to non-mutable: x", as JVM does; mutable fields still go through `deftype-set!-compiler` (`set!-mutable-field-as-local`, `deftype.clj`).
   - Done: any other target op (`:invoke`, `:dynamic-method`) raises "Invalid assignment target" from an `:else`, as JVM does.
     Before adding it, `else-harness.clj` (`magic-compiler/target/step0/`, run with `run-else-*.clj`) logged every `set!` target op over the bootstrap, the stdlib, nostrand and `integrated`'s `:build` (HEAD 8016c463ac): 184 sites, all `:instance-field`, `:instance-property`, `:static-field` or `:var`, none unhandled. All four builds pass with the `:else` in place. A `set!` on a `deftype`'s own field inside its body goes through `deftype-set!-compiler` and isn't counted.
   - Done: `:instance-method`/`:static-method` targets raise "Invalid assignment target", for `.foo`, `(. x (foo))` and static targets.
   - Test: `set!-invalid-target` (`interop.clj`), one row per throwing branch, each compiled with its value used and, inside a `fn` body, unused. A top-level `(do form nil)` wouldn't test the unused case: `compile-expression-top-level` compiles each form of a top-level `do` with its value used.
   - Done: an untyped `.-foo` target (`:dynamic-field`) uses `CallSiteSetMember` as is, so it writes property > field until step 6 (`dynamic-field-set`, `dynamic.clj`).
   - Done: untyped `(set! (.a x) v)` on a `deftype` with field `a` and interface method `a()` writes the field (`dynamic-set-skips-same-named-method`, `dynamic.clj`).
2. **Done: untyped `.-foo` called methods** (§6.2).
   - Done: `dynamic-field-compiler` (`core.clj`) uses a new call site, `CallSiteFieldOrProperty` (`Callsite.cs`): a field, else a property, never a method. Binding flags are unchanged; steps 5 and 6 apply to this class too.
   - Reads only. `set!` on an untyped `.-foo` keeps `CallSiteSetMember` until step 6.
   - The `*legacy-dynamic-callsites*` branch stays on `Dispatch.InvokeZeroArityMember`, so it still calls methods; step 6 decides whether the legacy entry points stay.
   - Done: Unity's IL2CPP pass (`GenerateGenericWorkaroundMethods.cs`) finds call sites by class name, so it now handles the new class too. Compiled against Unity's DLLs, not run through an IL2CPP build. Step 3's new call site needs the same check.
   - To do: refresh Unity's `Magic.Runtime.dll` (see the Decisions), which the refreshed Editor compiler needs.
   - Tests (`dynamic.clj`): `dynamic-field-read-skips-same-named-method`, `dynamic-field-reads-property`, `dynamic-field-read-without-field-or-property` (method-only, missing, null target). Field > property was checked once with a throwaway C# assembly; its permanent test is step 8.
3. **`(. x (foo))` reads fields and properties** (§6.3). Use a method-only zero-arg call site. Test: a field-only and a property-only name, known and unknown type, both error.
4. **Compile time doesn't separate static and instance methods** (§6.5). `magic-compiler/src/magic/analyzer/analyze_host_forms.clj:162-167` (`GetMethods()` without flags). Filter by instance or static. Test: `(.S x)` with `S` static and `(. System.Object GetHashCode)` give compile errors instead of invalid IL.
5. **Runtime doesn't separate static and instance members** (§6.5). `magic-runtime/Magic.Runtime/Callsite.cs:244-258` (default binding flags). Filter instance only. Test: untyped `(.S x)` gives a clear error instead of `IndexOutOfRangeException`.
6. **Compile-time and runtime orders differ** (§6.1). Replace `analyze_host_forms.clj:84-92` (`.-foo`) and `:168-179` (`.foo`), `Callsite.cs:201-213` (`CallSiteSetMember`) and `:244-258` (`CallSiteZeroArityMember`), and `magic-runtime/Magic.Runtime/Dispatch.cs:26-63` (legacy) with the shared resolver.
   - Test: inside a `deftype` with field `^:unsynchronized-mutable a` and a same-named interface method, `(set! (. this a) v)` errors, and `(set! a v)` and `(set! (.-a this) v)` write the field; the same with a protocol method `a`. Needs step 1's raise.
   - Open: move `Dispatch.cs`'s legacy entry points (`SetMember`, `InvokeZeroArityMember`, `InvokeInstanceMethod`, `InvokeStaticMethod`, `InvokeConstructor`) onto the resolver, or delete them? They run only when `*legacy-dynamic-callsites*` (`magic-compiler/src/magic/flags.clj:22`, default false) is bound true. Nothing in the repo or `integrated`'s `magic.edn` binds it, and no committed `.clj.dll` calls them: `magic.core.clj.dll` holds two of the names only as string literals in the compiler's own legacy branch (byte search). The rest of `Dispatch` stays: every generated call site calls `Dispatch.BindToMethod` or `BindToConstructor`. Deleting them also means deleting the flag and its branches in `core.clj` (`fallback-dynamic-method-compiler`, `dynamic-zero-arity-compiler`, the constructor and `set!` paths).
7. **Records' `.count` differs from JVM.**
   - Known type: `.count` on a record with a `count` field returns the field, because the merge order puts the field over the interface method.
   - Unknown type: `.count` throws on every record, `count` field or not: `(.count (identity (->R2 1)))` gives `ArgumentException` (ClojureCLR 1). Record `count`, `cons` and `assoc` are private explicit implementations (`clojure.lang.Counted.count`, …), and the runtime doesn't search interfaces; `seq`, `meta`, `empty` and `equiv` are public.
   - Kind-first ranking plus the runtime interface search makes the interface method win on both paths, as on JVM, so making them public shouldn't be needed. Test `(defrecord R [count meta])`, known and unknown type (§2), and untyped `.count` on a record without a `count` field.
   - It also fixes `ICollection.Count` on such a record: `get_Count` (`core_deftype.clj:256`) calls `(.count this#)`, which returns the field today. Test `(.Count ^System.Collections.ICollection (->R 10 20))` is 2.
8. **Regression tests for the order.** One test per §2 row not already covered by steps 1-5, in `magic-compiler/test/magic/test/interop.clj` (known type) and `dynamic.clj` (unknown type); C# shapes need a test assembly or BCL types with the same shape. The probe scripts named in the record are gone, so rewrite the C# shapes from the §2 table, which has their results.
9. **Docs.** Record the order in `docs/clojure-divergences.md`.
   - Update its `(set! (. this a) 2)` row and the paragraph on `(. this a)` ("Which members `set!` writes, and how it rounds"): they say MAGIC writes the field, and step 6 makes it a compile error, as on JVM.
10. **The reverse shape resolves to the base field** (§2, base field `bar` / subclass property `bar`). After C lands, decide whether the more-derived declaration should win between a field and a property, with field-first when both are declared on the same type.
11. **Done: `set!` inside a `deftype` wrote `this` when the target was another instance of the type** (§6.7).
    - `deftype-set!-compiler` (`core.clj:2261`) compiles the object the target names, and uses `ldarg-0` only for the bare form `(set! foo v)`, which names none. In the PR for step 1.
    - This also fixes `(set! (.-n this) v)` in a closure, where argument 0 is the closure.
    - Tests (`deftype.clj`): `set!-field-of-another-instance` (`.-n` and `(. o n)`, value used and unused) and `set!-field-of-this-in-a-closure`.
    - Not fixed: the bare `(fn [] (set! n v))` in a method still uses `ldarg-0`, so it compiles without writing `n`; JVM and ClojureCLR reject it. Tracked in #311.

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
