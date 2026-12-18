# Zero-argument member access in MAGIC

How MAGIC resolves `(.foo x)`, `(.-foo x)`, `(. x (foo))` and `set!` on them.
Findings, measured divergences, history, `integrated`'s usage and the options: [zero-argument-member-access-record.md](zero-argument-member-access-record.md) (§ numbers below refer to it).

## Decisions

- **Lookup order (option C in §7), provisional, the same whether or not the target's type is known at compile time:**
  - `.foo`: method > field > property.
  - `.-foo`: field > property, never a method.
  - `(. x (foo))`: method only.
  - `set!`: field > property; with a known type, a name that has a zero-arg method is an invalid assignment target, as on JVM.
  - Why: the JVM server and MAGIC devices are the permanent pairing for shared code; JVM's rule is deliberate and tested (CLJ-1363), while ClojureCLR's field-first order has no recorded rationale. Field before property fixes the Unity field clash (§4) but gets the reverse shape (subclass property hiding a base field) wrong. Taken before step 0 measured the blast radius.
- **Interfaces are searched on both paths, ranked after the class's own members.** Explicit interface implementations keep resolving through the class type, now at runtime too (§6.6). Class fields beat interface properties, which fixes record `Count`/`Keys` equality (§4). JVM needs no ranking: Java has no explicit implementations.
- **Munging is out of scope.** It changes generated type layouts and is independent of lookup order; `integrated` writes no munged names on CLR branches.
- **Skip the Unity `Magic.Runtime.dll` refresh** unless a test needs it.

## Sketch

- One resolver in `Magic.Runtime` (§7, cost), parameterised by name, instance or static, and whether methods are allowed (`.foo`) or not (`.-foo`, `set!`). It applies the order above, class members first, then interface members.
- Ship the compile-time and runtime changes in one release, so the two paths can't disagree in `integrated`.

## Steps

0. **Blast radius of the new order unmeasured** (§7, cost). Temporarily log every compile-time site where more than one member kind matches, during a bootstrap and an `integrated` build; check the list for sites whose result changes.
1. **`set!` silently compiles to nothing for some targets** (§6.4).
   - Provisional, confirm before implementing: when the target's op is `:error`, throw its stored `:exception` from `set!-compiler`, so the analyzer's error surfaces.
   - Raise "Invalid assignment target" for `:instance-method`/`:static-method`.
   - Add a `:dynamic-field` case (field > property). `CallSiteSetMember` keeps property > field until step 6.
   - Test: each target kind, value used and unused.
2. **Untyped `.-foo` calls methods** (§6.2). Use a field > property call site. Test: a `deftype` field with a same-named method, untyped `.-foo` returns the field.
3. **`(. x (foo))` reads fields and properties** (§6.3). Use a method-only zero-arg call site. Test: a field-only and a property-only name, known and unknown type, both error.
4. **Compile time doesn't separate static and instance methods** (§6.5). `magic-compiler/src/magic/analyzer/analyze_host_forms.clj:162-167` (`GetMethods()` without flags). Filter by instance or static. Test: `(.S x)` with `S` static and `(. System.Object GetHashCode)` give compile errors instead of invalid IL.
5. **Runtime doesn't separate static and instance members** (§6.5). `magic-runtime/Magic.Runtime/Callsite.cs:244-258` (default binding flags). Filter instance only. Test: untyped `(.S x)` gives a clear error instead of `IndexOutOfRangeException`.
6. **Compile-time and runtime orders differ** (§6.1). Replace `analyze_host_forms.clj:84-92` (`.-foo`) and `:168-179` (`.foo`), `Callsite.cs:201-213` (`CallSiteSetMember`) and `:244-258` (`CallSiteZeroArityMember`), and `magic-runtime/Magic.Runtime/Dispatch.cs:26-63` (legacy) with the shared resolver.
7. **Records' `.count` still differs from JVM.** MAGIC implements record `count`/`seq`/… as private interface methods, so `.count` on a record with a `count` field returns the field. Decide whether to make them public; otherwise document the residual divergence.
8. **Regression tests for the order.** One test per §2 row not already covered by steps 1-5, in `magic-compiler/test/magic/test/interop.clj` (known type) and `dynamic.clj` (unknown type); both files carry uncommitted edits. C# shapes need a test assembly or BCL types with the same shape. The probe scripts named in the record live in a temporary scratchpad: copy what's needed before it's cleared.
9. **Docs.** Record the order in `docs/clojure-divergences.md`.
10. **The reverse shape resolves to the base field** (§2, base field `bar` / subclass property `bar`). After C lands, decide whether the more-derived declaration should win between a field and a property, with field-first when both are declared on the same type.
