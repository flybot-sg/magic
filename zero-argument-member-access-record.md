## Short answer

- **MAGIC doesn't agree with itself.** When the target's type is known at compile time it prefers property, then field, then method. When the type is unknown, the runtime prefers method, then property, then field. JVM Clojure and ClojureCLR each use one order everywhere, and the two orders differ from each other.
- **The order only matters when one name belongs to more than one kind of member** (field, property, method). That happens with Unity components, Clojure records and `deftype`s, and C# subclasses that hide an inherited member.
- **Nothing in `integrated` hits such a name today,** so every option below leaves its behaviour unchanged. I checked this by reading the code and testing the same shapes; I didn't run `integrated`'s test suites.
- **My recommendation (my judgment):** follow neither exactly. For `.foo`: method, then field, then property. For `.-foo`: field, then property, never a method. Use that order both when the type is known and when it isn't, and fix the `set!` and static-member bugs listed below.

I tested with JVM Clojure 1.12.5, ClojureCLR 1.12.6 and MAGIC `develop` at 680ae3f8 (run through `nos` on Mono). That commit behaves the same as v0.14.0, the version `integrated` uses, on all these paths. `magic-unity` ships ClojureCLR 1.11.0-flybot in the Unity Editor; I read its code (same order) but didn't run it.

## 1. How each implementation resolves these forms

All three rewrite `(.foo x)` to `(. x foo)` and `(.-foo x)` to `(. x -foo)`. tools.analyzer only parses them, into `:host-interop`, `:host-field` and `:host-call` (the `(. x (foo))` form), and leaves resolution to each platform's passes. tools.analyzer.jvm resolves `:host-interop` method first; MAGIC's own pass doesn't follow it.

| Form | JVM | ClojureCLR | MAGIC |
|---|---|---|---|
| `.foo`, type known | zero-arg method, else field; neither → runtime reflection | field → property → method, first match wins; neither → runtime lookup | collects all three and the last one merged wins: property > field > method; neither → compile error (`analyze_host_forms.clj:168-179`) |
| `.foo`, type unknown | method, else field (`Reflector.java:454`) | field → property → method | `CallSiteZeroArityMember`: last match wins, so method > property > field (`Callsite.cs:244-258`) |
| `.-foo`, type known | field only | field → property; neither → falls back to the runtime lookup, which does call methods | property > field, never a method; neither → compile error |
| `.-foo`, type unknown | field only | same runtime lookup as `.foo` | same call site as `.foo`; the `-` is ignored |
| `(. x (foo))` | method only | method only | method if one is found at compile time; otherwise falls back to the zero-arity call site, which also reads fields and properties |
| `set!`, type known | field; if a zero-arg method exists → "Invalid assignment target", also on `this` inside a `deftype` for interface and protocol methods (`Compiler.java:984-992`) | field → property; method → "Invalid assignment target" | property > field; on a method, a missing member, or an untyped `.-foo` it compiles to nothing. Inside a `deftype`, a target naming one of the type's own fields is written on `this`, whichever object the form names |
| `set!`, type unknown | field only | field → property | `CallSiteSetMember`: property > field |

Other differences:
- **Interfaces:**
  - JVM's `getMethods()` includes methods inherited from interfaces.
  - ClojureCLR walks interfaces only when the target's type is itself an interface.
  - MAGIC walks every interface at compile time, even for class types, but never at runtime.
- **Static members:** MAGIC doesn't separate static from instance members on either path. `(. System.Object GetHashCode)` produces invalid IL.
- **Duplicate property names:** both CLR runtimes call `Type.GetProperty(name)`, which throws `AmbiguousMatchException` when a subclass redeclares a property with a different type.
- **Name munging:** JVM and ClojureCLR munge both the member name and the `deftype` field name (`a-b` becomes `a_b`). MAGIC munges neither, so `.a-b` works on MAGIC and `.a_b` doesn't. Lookups are case-sensitive everywhere.

## 2. Divergences, measured

Results below are from running each form; "known" and "unknown" are MAGIC with and without the type known at compile time.

| Example | JVM | ClojureCLR | MAGIC known | MAGIC unknown |
|---|---|---|---|---|
| `(deftype T [a] I (a [_] "method"))`, `(. t a)` (JVM's CLJ-1363 test) | method | field | field | method |
| same type, `(. t -a)` | field | field | field | **method** |
| `(defrecord R [count meta])`, `(.meta r)` | nil (the `meta()` method) | 20 | 20 | nil |
| same record, `(.-meta r)` | 20 | 20 | 20 | **nil** |
| same record, `(.count r)` | 2 (method) | 10 | 10 | 10 |
| `(defrecord R2 [x])`, `(.count r)` | 1 | 1 | 1 | **`ArgumentException`** |
| `(defrecord K [Count Keys])`, `(.-Count ^K k)` | 1 | 1 | **2** (`ICollection.Count`) | 1 |
| same record, `(= (->K 1 2) (->K 1 2))` | true | true | **false** | |
| Unity shape: base property that throws, subclass field of the same name, `.rigidbody` | n/a | field | throws | throws |
| C#: base field `foo`, subclass method `foo()` | (Java same-class: method) | field | field | method |
| C#: base method `baz()`, subclass property `baz` | n/a | property | property | method |
| C#: base field `bar`, subclass property `bar` | n/a | field | property | property |
| `(.-M x)` where `M` is only a method | error | method | compile error | method |
| `(. x (f))` where `f` is only a field | error | error | field value | field value |
| `(set! (.M x) v)` where `M` is a method | compile error | compile error | silent no-op (`InvalidProgramException` if the value is used) | runtime error |
| `(set! (.-f x) v)` | sets the field | sets the field | sets the field | **silent no-op** |
| `(set! (. this pa) v)` in a `deftype` with mutable field `pa` and protocol method `pa` | compile error | sets the field | sets the field | |
| `(set! (. ^S6 o b) v)` in a method of `S6`, `o` another `S6` | sets `o.b` | sets `o.b` | **sets `this.b`** (`(.-b o)` too) | |
| `(.S x)` where `S` is a static method | error | error | `InvalidProgramException` | `IndexOutOfRangeException` |
| explicitly implemented interface member, through the class type | n/a | error | works | error |
| `(.a_b u)` for a `deftype` field named `a-b` | works | works | error | error |

## 3. What the history explains

- **JVM:** methods before fields is the original rule (`Compiler.java:984`).
  - CLJ-872 (595d0f7a, 2011) added `(. x -foo)` for ClojureScript, and switched records' internal field reads to `-fld`.
  - CLJ-1363 (5fda6cb2, 2014) made `.-` require a field even when the type is unknown, with the `T` test above.
- **ClojureCLR:** field → property → method since the port. The only rationale is a comment in `HostExpr.cs`: "The JVM version does not have to worry about Properties". Its port of CLJ-872 (c37469bc, 2012) only skips methods at compile time; the runtime lookup ignores the `-`. I found no ticket explaining the field-first choice.
- **MAGIC at compile time:**
  - The property-wins merge order dates from 2017 (38bd0145).
  - 471a7b45 (2020, #206) dropped the static/instance filter.
  - 8c9a0d7e (#32, 2026-06, shipped from v0.10.0) added the interface walk for properties. I infer this is what broke the `Count`/`Keys` record equality: before it, a record type exposed no properties.
- **MAGIC at runtime:** the call site began as field → property → method with early returns (bfc50165, 2022), the same as ClojureCLR. 05e5705d ("Refactor, implementation clean up", 2022-03-19) turned the returns into assignments, so the last match wins. That also made `set!` prefer properties. The commit message describes no change in behaviour, so I infer it was accidental. The legacy `Dispatch` path, unused by default, still has the original order.

## 4. When this matters in practice

- **C# types:** C# won't compile a field, property and method with the same name in one type. In C#-authored types a clash only arises when a subclass hides an inherited member. The CLR itself allows a same-type clash, and Clojure-generated types produce one: a `deftype` with field `pm` and protocol method `pm` has both as public members.
- **Unity:** in Unity 2022.3.62f3, `Component` still declares obsolete properties named `camera`, `rigidbody`, `renderer`, `collider`, `light`, `audio`, `animation` and six more. `rigidbody`'s getter throws `NotSupportedException` (I checked that one). MonoBehaviours commonly declare fields with these names, and MAGIC returns the throwing property on both paths.
- **Records:**
  - A field named `meta`, `count` or `seq` collides with the record's own method on JVM.
  - On MAGIC, fields named `Count`, `Keys`, `Values`, `IsReadOnly`, `IsFixedSize`, `IsSynchronized` or `SyncRoot` lose to the matching `ICollection`/`IDictionary` properties. That breaks MAGIC's own record equality (`core_deftype.clj:229`).

## 5. What `integrated` relies on

I read the committed state of all 29 `clojure-libs` submodules (332 dot-form lines). The only other Clojure is an old nostrand vendored in `Packages/unity-builder`, which is build tooling. No Clojure code touches Unity objects. Zero-argument usage falls into these groups:
- **Zero-arg methods on known types:** Clojure interfaces (`.count`, `.seq`, `.val`, `.hasheq`) and .NET types (`.ReadToEnd`, `.ToArray`).
- **Properties on known types:** `.Message ^Exception`, `.Ticks`, `.Length`, `.Current`.
- **Properties on unknown types, `:cljr` branches only:**
  - `.DayOfYear`, `.Day`, `.DayOfWeek`, `.Hour`, `.Minute` and others on untyped `fn` parameters (`hjd/prop` `utils.cljc:28-34`).
  - `.Value` in `clr.test.check`'s `random.clj:244`.
- **`deftype` fields read with `.-f` on type-hinted targets:** editscript's `Coord` and `HeapNode`, test.check's `RoseTree`.
- **`deftype` fields read with `.f` on untyped targets, in code shared by server and device:**
  - poker-utils `(.rm om)` (`onmap.cljc:183`, `combination.cljc:39`) and `(.m other)` (`onmap.cljc:121,125`).
  - poker-utils' `rm-access-test` expects `(.rm om)` to throw for a type without `rm` on every platform. MAGIC does throw.
- **`set!` on a mutable field from inside its own type:** loop-frame `subscribe.clj:11-12`, `(set! (. this last-result) result)`. This is a `.clj` file, so it loads on every platform. A copy of that type gave the same results on all three implementations.

No type `integrated` accesses has two kinds of member under one name; I compared every `deftype`/`defrecord`'s fields with its methods. It never uses `set!` on .NET objects or `.-` on properties. The shared forms therefore resolve the same on the JVM server and on devices.

Two latent hazards:
- fun-map's `(.a_val_pair o)` is `:clj`-only. Moved into a shared branch, it would fail on MAGIC, which names the field `a-val-pair`.
- `integrated`'s own docs say the Unity Editor runs the same source on either MAGIC (the default) or ClojureCLR. So today one codebase runs under three different lookup orders.

## 6. Bugs in MAGIC, whichever order you choose

1. The known-type and unknown-type orders differ.
2. `.-foo` is ignored at runtime: an untyped `.-foo` compiles to the same call site as `.foo` (`core.clj:872`).
3. `(. x (foo))` falls back to the call site that also reads fields and properties (`core.clj:768`).
4. `set!-compiler` (`core.clj:1316`) emits nothing for a method target, a static-method target, an untyped `.-foo` target, or a member the analyzer couldn't find. In the last case the analyzer's "Could not find instance method, field, or property" error is lost: `typed-pass*` (`typed_passes.clj:343`) stores it in the AST node, and only compiling that node raises it.
5. Static members reached through an instance produce invalid IL or an `IndexOutOfRangeException`.
6. Explicitly implemented interface members resolve when the type is known but not at runtime. Record `count`, `cons` and `assoc` are explicit implementations, so untyped `.count` throws on every record.
7. (Fixed, step 11 of the plan.) Inside a `deftype`, `set!` on one of the type's own fields writes `this` even when the form names another instance: `deftype-set!-compiler` (`core.clj:2248`) emits `ldarg-0` and never compiles the target.

## 7. Options

| Option | `.foo` / `.-foo` | Same results as | What changes |
|---|---|---|---|
| **A.** Keep the current orders, fix §6 only | as today | neither | Silent no-ops become errors. The known/unknown split, the Unity clash and the record-equality bug remain. |
| **B.** ClojureCLR's order | field > property > method / field > property | ClojureCLR | Fixes the Unity clash and record equality, and restores the runtime's 2022 order. Unknown-type `(. t a)` and `(.meta r)` start returning the field, which differs from the JVM server. |
| **C.** JVM's rule for fields vs methods, ClojureCLR's for properties | method > field > property / field > property; `set!` rejects a name that has a method, like JVM | JVM | Fixes Unity and record equality too. Known-type `(. t a)` and `(.meta r)` switch to the method, which differs from ClojureCLR. Matching JVM's record `(.count r)` needs the runtime to search interfaces: record `count`, `cons` and `assoc` are private explicit implementations, while `seq`, `meta`, `empty` and `equiv` are public. |
| **D.** The most-derived declaring type wins (C#'s hiding rule), with a tie-break inside one type | depends on the inheritance chain | neither | Handles inherited clashes the way C# does, but there's no reference implementation to test against, and it's the hardest to explain. |

**Cost (about the same for B, C and D):**
- The compiler change (`analyze_host_forms.clj`, `core.clj`) needs `bb dev-compiler` plus a paired bootstrap refresh.
- The runtime change (`Callsite.cs`, and `Dispatch.cs` for consistency) needs `bb build-runtime`. For Unity, run `bb check-drift` first, then `bb build-runtime`, then `dotnet build Magic.csproj -t:MagicUnity`.
- Runtime changes reach already-compiled DLLs as soon as Unity's `Magic.Runtime.dll` is updated. Compile-time changes reach consumers only on their next `nos build`, so the two can be out of step for a while.
- A single resolver in `Magic.Runtime`, called from both paths, would keep them in step by construction. It has to work on Mono's partly built types, where `GetProperty(name)` isn't supported, so it should list all fields, properties and methods and filter them itself.
- Existing tests are compatible with all options, including `.-Count` on `^IDictionary`.
- Blast radius at compile time: step 0 of [the plan](zero-argument-member-access-plan.md) logged every site where more than one member kind matches, over the bootstrap, the stdlib, nostrand and an `integrated` build. Each is a class member plus the same-kind interface member it implements, and none changes under C.

**Recommendation: C, with B as the fallback** if keeping the ClojureCLR Editor identical to devices matters more than matching the server:
- The permanent pairing for shared code is the JVM server and MAGIC on devices; ClojureCLR is the non-default Editor option.
- JVM's fields-versus-methods rule is deliberate and has a test (CLJ-1363). ClojureCLR's field-first order has no recorded rationale, and its `-` isn't enforced at runtime.
- B and C cost the same and both fix the two .NET-specific hazards found (the Unity field clash and record equality).

My test types and probe scripts are in `/private/tmp/claude-501/s/449285264136/scratchpad/za` (C# and .NET runs) and `/private/tmp/claude-501/s/449285264136/scratchpad/zj` (JVM runs); the `deftype` `set!` and record `.count` rows come from `/private/tmp/claude-501/s/449285264136/scratchpad/za/probe9.clj`, `/private/tmp/claude-501/s/449285264136/scratchpad/za/probe10.clj`, `/private/tmp/claude-501/s/449285264136/scratchpad/zj/probe_jvm4.clj` and `/private/tmp/claude-501/s/449285264136/scratchpad/zj/probe_jvm5.clj`. The `integrated` survey is in `/private/tmp/claude-501/s/449285264136/scratchpad/integrated-dot.txt` and `/private/tmp/claude-501/s/449285264136/scratchpad/integrated-types.txt`. That folder is temporary. I made no code changes.

I can publish this as a shareable page if you want to pass it along.
