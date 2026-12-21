using System;
using clojure.lang;
using UnityEditor;
using UnityEngine;

// Scratch probe, not for commit: evaluates the sys-func / gen-delegate forms
// through clojure.core/eval, which a MAGIC Editor routes to magic.api/eval.
static class SysFuncProbe
{
    static readonly string[] Forms =
    {
        "(clojure.lang.RT/classForName \"Object\")",
        "(clojure.core/macroexpand-1 '(sys-func [Object] [] 1))",
        "(gen-delegate |System.Func`1[System.Object]| [] 1)",
        "(sys-func [System.Object] [] 1)",
        "(sys-func [Object] [] 1)",
    };

    [MenuItem("MAGIC/Probe/Eval sys-func forms")]
    public static void Run()
    {
        Magic.Unity.Clojure.Boot();
        Debug.Log($"[SysFuncProbe] MAGIC_RUNTIME_IN_EDITOR={Magic.Unity.EditorRuntime.IsMagicEnabled()} Clojure.dll={typeof(RT).Assembly.GetName().Version}");
        var readString = RT.var("clojure.core", "read-string");
        var eval = RT.var("clojure.core", "eval");
        var prStr = RT.var("clojure.core", "pr-str");
        foreach (var src in Forms)
        {
            try
            {
                var result = eval.invoke(readString.invoke(src));
                var invoked = result is Delegate d ? $" invoked={prStr.invoke(d.DynamicInvoke())}" : "";
                Debug.Log($"[SysFuncProbe] OK   {src} => {prStr.invoke(result)}{invoked}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SysFuncProbe] FAIL {src} => {e}");
            }
        }
    }
}
