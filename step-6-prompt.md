You're working in /Users/parth/gh-repos/magic on branch fix/zero-arg-member-order.
Read CLAUDE.md, magic-compiler/CLAUDE.md, magic-runtime/CLAUDE.md and zero-argument-member-access-plan.md first.
The plan is the source of truth; its § numbers refer to zero-argument-member-access-record.md.
Steps 1-5 and 11 are done (step 5 is b0bd94f9).

Implement step 6 only: one member resolver in Magic.Runtime, used by both the compiler and the run-time call sites, so a form picks the same member whether or not the target's type is known.
Read the plan's Decisions and Sketch closely; they settle the order.
Leave the "Follow-ups" section and steps 7-10 and 12 alone, except where noted below.

## The order

- `.foo`: method > field > property. `.-foo`: field > property. `(. x (foo))`: method only.
- Interfaces are searched on both paths. Kind decides first; the class's own members beat interface members only within a kind.
- `set!` resolves its target as the form reads. With a known type, a `.foo` or `(. x foo)` target that lands on a zero-arg method is "Invalid assignment target"; `.-foo` never sees methods. Untyped `set!` ignores methods and writes field > property.
- Keep step 5's rule: instance targets match only instance members, static targets only static ones.

## Where the code is

- Compile time: `analyze-host-field` and `analyze-host-interop` in magic-compiler/src/magic/analyzer/analyze_host_forms.clj. Both merge the matches, so the last one wins (property > field > method).
- Run time: `CallSiteSetMember`, `CallSiteZeroArityMember`, `CallsiteInstanceMethod00` and `CallSiteFieldOrProperty` in magic-runtime/Magic.Runtime/Callsite.cs, and `SetMember` and `InvokeZeroArityMember` in Dispatch.cs.
- `set!`: `set!-compiler` and `deftype-set!-compiler` in magic-compiler/src/magic/core.clj.

## Watch for

- The compiler also passes TypeBuilders (a deftype while its own methods are compiled). Lookups by name such as `GetProperty(name)` aren't supported there, so the resolver must list members and filter them itself. A deftype's own methods aren't visible at that point (plan, Appendix).
- When a subclass hides a member, the most derived one must win. Today a subclass property that hides a base property of another type throws `AmbiguousMatchException` when untyped (`HidPT` in the probe below). `GetFields`, `GetProperties` and `GetMethods` return hidden members too.
- Several interfaces can declare the same member, such as the generic and non-generic `IEnumerator.Current`. Make the choice deterministic and check that it matches today's compile-time choice.
- Skip properties with index parameters and, for reads, those with no public getter (plan, step 6). Decide what `set!` does with a property that has no public setter, and tell me; the known-type path has its own error for that.
- Null targets use `typeof(Object)`. Don't change what they throw without saying so.
- Finding interface methods at run time creates delegates over interface types. Check whether Unity's IL2CPP pass (GenerateGenericWorkaroundMethods.cs) covers them, and say so if it can't be verified without an IL2CPP build.
- `Type/foo` static access that resolves today must keep resolving to the same member.
  Inherited static members are a known gap: `(System.Text.UTF8Encoding/GetEncodings)` and `System.Text.UTF8Encoding/UTF8` are compile errors, though `(. System.Text.UTF8Encoding (GetEncodings))` works (plan, Follow-ups). Don't fix it yet: when you show me the resolver's signature, say whether it can also search base types for a static target and what that would change, and I'll decide.
- Step 10 (base field / subclass property) is undecided. Follow the Decisions for now: field first.

## Legacy entry points

Keep them; the plan's step 6 says why.
Move `SetMember` and `InvokeZeroArityMember` onto the resolver.
The legacy branch can't tell `.foo` from `.-foo`: tell me if fixing that takes more than a small change.
An untyped instance call with exactly 20 arguments fails to compile. That is a known, older bug (future-minor-followups.md); leave it.

## Existing tools

Gitignored; run them from magic-compiler/.

- target/step5/: Shapes.cs and Shapes.dll (inherited, hidden and mixed static/instance members), shapes.clj and probe.clj, with step 5's output in shapes-last.txt and probe-last.txt. Run with `mono ../nostrand/bin/Release/net48/NostrandMain.exe target/step5/shapes.clj`. Extend a copy with the §2 shapes. `mono target/step5/Sites.exe <folder>` lists every untyped call site in a folder of DLLs.
- target/step0/: the step 0 harness, `check.clj` with the expected §2 results, and `run-*.clj`. Rerun it after the change, as the plan says.

## Order of work

1. Record today's results for the §2 rows and the probes, typed and untyped.
2. Write the tests in interop.clj (known type) and dynamic.clj (unknown type) and show them failing. Cover what the plan lists under step 6, including the `(set! (. this a) v)` cases with an interface method and a protocol method. Use deftypes or BCL types; tests that need a C# assembly are step 8. Assert exact values, exception types and messages, follow the existing `are` style, and give types defined inside `m/eval` unique names.
3. Before editing anything but tests, show me the resolver's signature and how each compiler and call-site caller will use it, then wait for my OK.
4. Implement it, build and test.

Step 6 will also change step 7's record cases (untyped `.count`, a record with a `count` field).
Measure and report them, but leave step 7's tests and its Done mark.

## Editing

- Edit `.clj` files with a script (exact-string replace, asserting one match), not Edit/Write: a hook runs cljfmt on the whole file and can corrupt `|System.Object[]|` type names. Check that `git diff` shows only your lines.
- Don't edit Generated/*.g.cs by hand.

## Building and testing

- Run `bb build-runtime` first, so the resolver exists before the compiler refers to it, then `bb dev-compiler`. `bb test` doesn't see src/magic edits until `bb dev-compiler` has run.
- `bb dev-compiler` rewrites committed DLLs. List which `.clj.dll`s changed and explain why, separating real code changes from line-number changes.
- Then run the full suite: 27 namespaces, 323 tests and 2,547 assertions before your new tests. It can be split into parallel `bb test <namespaces>` runs, but keep deterministic, errors, load, nostrand, pipeline and stdlib in one group because they use temp files. Run `bb test-runtime` too (287 tests).
- Don't run `bb clean` or `bb build`.
- If magic-unity/Runtime/magic/Clojure.dll or Magic.Runtime.dll was rewritten, restore it with `git checkout --`. Refreshing Unity's Magic.Runtime.dll and the IL2CPP smoke build are step 12: don't do them here, but add anything step 6 makes them need to check.
- Don't open ~/git-repos/integrated. If you think its build should be compared, say so and ask.
- Don't commit anything, and leave uncommitted or untracked files that aren't yours alone. I may commit while you work, so take any "before" version from an explicit commit hash, not HEAD.

## Docs

- Mark step 6 done in the plan, short and in its existing style. Update the lines in steps 1, 2, 3 and 5 that leave something to step 6, and the record's §6 item 1.
- docs/clojure-divergences.md: step 9 covers recording the order, but its `(set! (. this a) 2)` row and the paragraph on `(. this a)` become wrong with this step, so fix those two now and note it under step 9.
- Add entries under `## Unreleased` in CHANGELOG.md, matching their neighbours and marked **Breaking:** where they are. Don't invent an issue number.

When you're done, report what changed, what you ran with results, which forms now resolve differently (before and after), and anything you couldn't do or that surprised you.
