# Follow-ups from the untyped `set!` fix

Levels 5–8 of the cleanup ladder for #302.
Levels 3 and 4 are done on `fix/zero-arg-member-order`:
`compile-set!` emits every store,
and `:dynamic-field` and method targets are handled.
Line numbers are as of `b1551967`.

## Level 5: runtime cleanup (`Callsite.cs`, `Binder.cs`, `Dispatch.cs`)

These are independent of the compiler and could each be a separate issue.

### Error and `nil` handling

**A `nil` target throws `NullReferenceException` instead of the call site's error.**
`magic-runtime/Magic.Runtime/Callsite.cs:219` builds its message with `o.ToString()`.
`CallSiteZeroArityMember` already guards this (`Callsite.cs:264`).
Repro: `(let [x (identity nil)] (set! (.Val x) "v"))`.

**The legacy `Dispatch.SetMember` throws on a `nil` value.**
`magic-runtime/Magic.Runtime/Dispatch.cs:29` calls `value.GetType()` unconditionally.
It only runs under `*legacy-dynamic-callsites*`, which `magic.test.dynamic` binds (`dynamic.clj:81`).
Repro: `(set! (.Val x) nil)` on an untyped `clojure.lang.Box`, with the flag bound.

### Caching

**The set-member cache is keyed on the value's type as well as the target's.**
`Callsite.cs:186` says so in a TODO.
`CallSiteCache02` keys on `(o.GetType(), value.GetType())`,
but the cached setter depends only on the target's type.
A site that sees `1`, then `1.0`, then `nil` misses three times and reflects each time.
A target-only key needs a cache whose delegate type is `CallsiteFunc<object, object, object>`:
`CallSiteCache01` stores `CallsiteFunc<object, object>`.

### Conversion semantics in `Binder.ConvertArgument`

`magic-runtime/Magic.Runtime/Binder.cs:19`. Measured on develop:

| Member type | Value | Result |
|---|---|---|
| `Int32` | `2.5` / `3.5` | `2` / `4` (round half to even) |
| `Int32` | `"42"` | `42` (strings are parsed) |
| `String` | `5` | `"5"` |
| `IComparable` | `5` | `InvalidCastException` |
| `DayOfWeek` | `"Monday"` | `ArgumentException` |

**Assignable values fail.**
`Convert.ChangeType` converts only between `IConvertible` types and `Object`,
so an `Int64` going to an `IComparable` throws even though `Int64` implements it.
Returning the value unchanged when `type.IsInstanceOfType(argument)` fixes it.

**Typed and untyped `set!` round differently.**
A typed store emits `conv.i4`, which truncates: `3.5` becomes `3`.
The call site rounds half to even: `3.5` becomes `4`.
`dynamic-set-converts-to-member-type` pins the call-site rounding (`dynamic.clj:87`, `1.5` → `2`).
Clojure's `RT` casts for numeric targets would make the two agree.

**`Binder` is shared with every dynamic method call.**
A conversion change also reaches `(.Substring (identity "hello") 2.5 3.2)` (`dynamic.clj:18`) and every other dynamic call.

### Small cleanups

**Both `GetSetMemberDelegate` overloads have identical `IsPrimitive` branches.**
`Callsite.cs:151`, `:167`.
Merge the branches, and share one helper between fields and properties.

**Keep `Invoke`'s `Object` return.**
Making it `void` changes its signature,
so every already-compiled `.clj.dll` that calls it would throw `MissingMethodException` until a bootstrap.
`compile-set!` pops the return value, which costs nothing.

## Level 6: one call helper across the dynamic compilers

Today each compiler decides for itself that a call takes `Object`,
and has to remember to emit the conversion.
`dynamic-set-member-compiler` forgot.

**The call-site prologue is copied five times in `magic-compiler/src/magic/core.clj`.**
The `[ThreadStatic]` field, the null check and the lazy `newobj` are in:

- `cached-dynamic-instance-method-compiler` (`:768`)
- `cached-dynamic-static-method-compiler` (`:809`)
- `dynamic-zero-arity-compiler` (`:850`)
- `dynamic-constructor-compiler` (`:877`)
- `dynamic-set-member-compiler` (`:1284`)

One helper could return the field and its prologue.

**Argument and result conversions could come from the callee's `MethodInfo`.**
A helper such as `(emit-call method-info arg-asts result-type)` would:

- compile each argument and convert it to the parameter type read from `.GetParameters`;
- convert `.ReturnType` to the node's type.

`Object` would then appear only because `Invoke` declares it.
`magic-function-invoke-compiler` (`:1214`) already converts each argument to its parameter type this way.

**Two compilers convert their result in the opposite direction from the rest.**
`magic-function-static-invoke-compiler` (`:1212`) and `magic-function-invoke-compiler` (`:1235`)
end with `(convert ast (.ReturnType best-method))`,
which converts from the node's type to the return type.
`ifn-invoke-compiler` (`:1159`) converts from the stack's type to the node's type.
It's harmless while `types.clj`'s `:invoke` rule infers the same type,
but both are off by default (`*direct-linking*`, `*strongly-typed-invokes*`), so little exercises them.

## Level 7: catch invalid IL automatically

`bb test` catches invalid IL only in forms a test runs.
Mono rejects a raw `int64` passed as `Object` with `InvalidProgramException`,
but it accepts some mismatches silently:
`brtrue` on a boxed `false` takes the branch, because it only tests for non-null.

**ILVerify in CI.**
Run .NET's IL verifier over the `.clj.dll`s the bootstrap writes.
It's the cheapest option to try.
I haven't run it: it needs the `net48` reference assemblies,
and may report existing issues that need triage first.

**A stack-type checker in mage.**
Mage knows every instruction, and the `MethodInfo` of every call,
so it could simulate stack types in tests or behind a debug flag.
Errors would name the form, instead of Mono's `IL_004f: callvirt`.
This is the larger job.

## Level 8: typed property setters

**The set-member call site sets every member through reflection.**
`GetSetMemberDelegate` (`Callsite.cs:149`, `:165`) wraps `FieldInfo.SetValue` and `PropertyInfo.SetValue`.
A property setter is an ordinary method (`set_Capacity`),
so the site could reuse the typed `GetMethodDelegateNN` machinery that method call sites use
(`magic-runtime/Magic.Runtime.Callsites/GetMethodDelegate.mustache`).
Fields would keep reflection.

**IL2CPP limits this.**
A generic instantiated over a value type exists only if IL2CPP saw it at build time.
`Callsite.cs:108` warns about the generated dummy code this needs,
and `workaround-callsite` (`core.clj:760`) emits such dummies but nothing calls it.

This is the only purely performance option.
Nothing is benchmarked yet: measure before starting it.
