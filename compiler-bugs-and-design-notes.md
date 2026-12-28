# Compiler bugs and design notes

Bugs found in passing, and design changes to consider.
Nothing here has been implemented.

## Bugs

### `map->R` gives invalid IL for a record with a primitive field

No issue yet.
With `(defrecord R [^long a])`, `(map->R {:a 5})` throws `InvalidProgramException`, whatever the map holds and however many fields the record has.
`^int` and `^double` fields fail too; `^String` and unhinted fields work, and so does `(->R 5)`.

**Likely cause (from reading the code):** the record's static `create` method, emitted in `magic-compiler/src/magic/core.clj`, reads each field with `valAt`, which returns an `Object`, and passes it to the constructor without unboxing it to the field's type.

### A static call with the wrong name or number of arguments compiles

No issue yet.
On the JVM, a static call is a compile error when no method has that name and number of arguments.
MAGIC only reports it at compile time when the call has no arguments:

| Form | JVM | MAGIC |
|---|---|---|
| `(. Math (nope 1))` | compile error | throws at run time |
| `(. Math (Max (identity 1)))` (`max` on the JVM) | compile error | throws at run time |
| `(. Math (Sqrt 1 2))` (`sqrt` on the JVM) | compile error | returns `1.0`, ignoring the `2` |

**Likely cause (from reading the code):** `analyze-host-call` turns a static call without a match into a `:dynamic-static-method`, without checking that a method with that number of arguments exists.
When the class has only one method with that name, it picks that method without checking the number of arguments.

### A dynamic call accepts `nil` for a primitive parameter

No issue yet.
When the argument types are only known at run time, a `nil` matches a parameter such as `long`, so the call fails after the method is chosen instead of being reported as a call that matches nothing:

| Form | JVM (`max`, `substring`) | MAGIC | MAGIC with `*legacy-dynamic-callsites*` |
|---|---|---|---|
| `(Math/Max (identity 1) (identity nil))` | `IllegalArgumentException`, no matching method | `NullReferenceException` | returns `1` |
| `(Math/Max (identity nil) (identity nil))` | `IllegalArgumentException`, no matching method | `AmbiguousMatchException` | `AmbiguousMatchException` |
| `(.Substring (identity "hello") (identity nil))` | `NullPointerException` | `NullReferenceException` | returns `"hello"`, using `nil` as `0` |

The wrong results with the legacy flag are the worst case, because nothing is thrown.

**Likely cause (from reading the code and the stack traces):** `BindToMethod` in `magic-runtime/Magic.Runtime/Binder.cs` asks .NET's default binder first, and that binder lets `null` match any parameter type.
The call site's delegate then fails to unbox the `null`, while the legacy path calls `MethodBase.Invoke`, which turns it into the type's default value.

### Tracked in #311

Both are in [#311](https://github.com/flybot-sg/magic/issues/311), with examples and causes.
Only what it doesn't say is kept here.

- **A quoted form with a type hint loses its value.**
  Any of the options in [How type hints are represented](#how-type-hints-are-represented) fixes it.
  The `:tagged` wrapper also removes `:tag` from the form's metadata, so check that the returned value keeps it.
- **Using a member of a struct-typed `deftype` field gives invalid IL.**
  With a `DictionaryEntry` field `e`, `(set! (.Value e) 5)` fails earlier, with `Local e not bound`.
  Once `deftype-set!-compiler` can compile the type's own fields there (#311's first group), it gives invalid IL too.

## Design

### How type hints are represented

> **Decide [#273](https://github.com/flybot-sg/magic/issues/273) first:** should a hint convert the value at all?
> On the JVM and ClojureCLR it doesn't: with `x` as `5.7`, `^long x` returns `5.7`, but MAGIC returns `5`.
>
> - **If hints keep converting,** the options below stand as written.
> - **If MAGIC matches the JVM,** a hint only tells the compiler the type, and the code that uses the value casts it, as in `(.Length ^String x)`.
>   B and C then lose their purpose, since both exist to place the conversion.
>   The rejected option, a `:tag` key on the node, becomes the natural choice.
> - **A is useful either way,** because it only stops wrapping forms that should never be converted.

**Today:** `wrap-tagged-expressions` puts every hinted expression, except a binding, inside a `:tagged` node.
`tagged-compiler` compiles the inner node, then converts the result to the hinted type.

**Problem:** the wrapper hides the real node, so code that checks a child's `:op` or reads its keys must look through it.
A conversion only makes sense where a value is read, but the pass also wraps:

| Position | What it is | Result |
|---|---|---|
| `set!` target | a place to write to | needs a `:tagged` case in both `set!-compiler` and `deftype-set!-compiler` |
| `by-ref` argument | an address | needs a `:tagged` case in `analyze-byref` |
| quoted form | data | loses its value ([#311](https://github.com/flybot-sg/magic/issues/311)) |

**Options:**

| | Option | Quote bug | `set!` cases | Cost |
|---|---|---|---|---|
| A | Don't wrap `set!` targets and quoted forms | fixed | removed | small |
| B | Keep the hint on the node, convert in `compile` | fixed | removed | large |
| C | Keep the hint on the node, add conversion nodes in a last pass | fixed | removed | medium to large |

**A. Narrow the wrapper.**
The pass sees one node at a time and not its parent, so the `:set!` and `:quote` nodes would have to mark their child first.
`by-ref` keeps its `:tagged` case, because it uses the hint to choose an overload.

**B. Convert in one shared place.**
`compile` already adds a step after `compile*`, for struct addresses.
The conversion would go beside it:

```clojure
[(compile* ast compilers)
 (maybe-compile-reference-to ast)]   ; a (maybe-convert-to-hint ast) would go here
```

- Values go through `compile`, so none can miss the conversion.
- `set!` targets and quoted constants don't go through it, so they aren't converted.
- `:op` checks see the real node.
- Each node then has two types, its own and the hinted one, and every caller has to use the right one. `ast-type` already prefers the hint, and `ast-type-ignore-tag` ignores it.
- A pass that replaces a node has to keep the hint.

**C. Convert in a last pass.**
The analyzer passes see the hint as a key on the node.
One final pass then adds conversion nodes, only where a value is read.

**Rejected:** a `:tag` key on the node, as in `tools.analyzer.clr`, with each consumer converting for itself.
A consumer that forgets could emit invalid IL.

**Suggestion:** A first, since it is small and fixes the bug.
B looks like the cleanest design, but only a larger refactor justifies it.
