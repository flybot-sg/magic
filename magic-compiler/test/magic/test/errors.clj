(ns magic.test.errors
  (:require [clojure.test :refer [deftest is testing]]
            [clojure.string :as string]
            [magic.api :as m]
            [magic.analyzer.util :as util]
            [magic.analyzer.errors :as errors]
            [magic.test.common :refer [nos temp-dir]])
  (:import [System.IO Directory File Path]
           [System.Reflection AssemblyName TypeAttributes]
           [System.Reflection.Emit AssemblyBuilderAccess]))

(defn- root-message [^Exception e]
  (if-let [inner (.InnerException e)]
    (recur inner)
    (.Message e)))

(deftest unloaded-dll-hint
  (let [dir (Path/Combine (Path/GetTempPath) (str "magic-test-dll-hint-" (gensym)))
        original (Environment/GetEnvironmentVariable "CLOJURE_LOAD_PATH")]
    (Directory/CreateDirectory dir)
    (File/WriteAllText (Path/Combine dir "my_interop.dll") "")
    (try
      (Environment/SetEnvironmentVariable "CLOJURE_LOAD_PATH" dir)
      (testing "matching DLL on the load path produces a hint naming it"
        (let [hint (util/unloaded-dll-hint 'my_interop.Parser)]
          (is (string? hint))
          (is (string/includes? hint "my_interop.dll"))))
      (testing "nested type names fall back to shorter prefixes"
        (is (string? (util/unloaded-dll-hint 'my_interop.Deep.Nested.Type))))
      (testing "no matching DLL stays silent"
        (is (nil? (util/unloaded-dll-hint 'absent_lib.Type))))
      (testing "unqualified names stay silent"
        (is (nil? (util/unloaded-dll-hint 'Parser))))
      (testing "missing-type error carries the hint"
        (let [msg (try
                    (errors/error ::errors/missing-type {:type 'my_interop.Parser})
                    (catch Exception e (.Message e)))]
          (is (string/includes? msg "my_interop.dll"))))
      (testing "compiled deferred import fails at load with the hint when the type never loads"
        (let [msg (try
                    (m/eval '(clojure.core/import* "my_interop.Parser"))
                    (catch Exception e (root-message e)))]
          (is (= (str "Unable to find type: my_interop.Parser; found " (Path/Combine dir "my_interop.dll")
                      " on the load path but no loaded assembly defines this type,"
                      " load it before :import, see docs/native-assemblies.md in the MAGIC repo")
                 msg))))
      (testing "compiled deferred import with no matching DLL fails without a hint"
        (let [msg (try
                    (m/eval '(clojure.core/import* "absent_lib.Type"))
                    (catch Exception e (root-message e)))]
          (is (= "Unable to find type: absent_lib.Type" msg))))
      (finally
        (Environment/SetEnvironmentVariable "CLOJURE_LOAD_PATH" original)
        (Directory/Delete dir true)))))

(defn- write-loaded-lib-dll!
  "Writes dir/loaded_lib.dll, defining the empty public type loaded_lib.Probe."
  [dir]
  (let [asm (.DefineDynamicAssembly AppDomain/CurrentDomain (AssemblyName. "loaded_lib")
                                    AssemblyBuilderAccess/Save dir)
        mod (.DefineDynamicModule asm "loaded_lib" "loaded_lib.dll")]
    (.CreateType (.DefineType mod "loaded_lib.Probe" TypeAttributes/Public))
    (.Save asm "loaded_lib.dll")))

(defn- write-file! [dir rel text]
  (let [path (Path/Combine dir rel)]
    (Directory/CreateDirectory (Path/GetDirectoryName path))
    (File/WriteAllText path text)))

(deftest import-after-its-loader-compiles-silently
  ;; The ns form compiles before its :require runs, so the :import's type is
  ;; not loaded yet when the import compiles.
  (let [dir (temp-dir)]
    (try
      (Directory/CreateDirectory (Path/Combine dir "lib"))
      (write-loaded-lib-dll! (Path/Combine dir "lib"))
      (write-file! dir "deps.edn" "{:paths [\"src\" \"lib\"]}")
      (write-file! dir "src/my/load_dll.clj"
                   "(ns my.load-dll (:require [clojure.string :as str]) (:import [System.IO Path File]))
                    (let [roots (str/split (Environment/GetEnvironmentVariable \"CLOJURE_LOAD_PATH\")
                                           (re-pattern (str Path/PathSeparator)))]
                      (when-let [dll (some #(let [p (Path/Combine % \"loaded_lib.dll\")] (when (File/Exists p) p)) roots)]
                        (assembly-load-from dll)))")
      (write-file! dir "src/my/core.clj"
                   "(ns my.core (:require [my.load-dll]) (:import [loaded_lib Probe]))
                    (defn run [] (println (.Name Probe)))")
      (let [{:keys [exit out err]} (nos dir "my.core/run")]
        (is (= 0 exit) err)
        (is (= "Probe" (string/trim out)))
        (is (= "" err)))
      (finally (Directory/Delete dir true)))))

(deftest bare-type-name-resolves-only-through-imports
  (testing "classForName does not match a short name"
    (is (nil? (clojure.lang.RT/classForName "Stopwatch"))))
  (testing "an unimported short name is a missing type"
    (is (= "Unable to resolve type hint Stopwatch while analyzing form s"
           (try (m/eval '(fn [^Stopwatch s] (.IsRunning s)))
                (catch Exception e (root-message e)))))
    (is (= "Could not invoke zero arity member `GetConstructors` on target null."
           (try (m/eval '(Stopwatch.))
                (catch Exception e (root-message e)))))
    (is (= "No compiler for :maybe-host-form"
           (try (m/eval '(Stopwatch/StartNew))
                (catch Exception e (root-message e))))))
  (testing "the full name resolves"
    (is (false? (m/eval '(.IsRunning (System.Diagnostics.Stopwatch.)))))))

(deftest constant-without-print-dup
  (testing "unembeddable constant fails at compile time naming print-dup"
    (let [msg (try
                (str (m/eval (list 'fn [] (System.Random.))))
                (catch Exception e (root-message e)))]
      (is (string/includes? msg "print-dup")))))

;;; a non-IFn callee throws a catchable cast error rather than failing verification

(defn- root-type-name [^Exception e]
  (if-let [inner (.InnerException e)]
    (recur inner)
    (.Name (.GetType e))))

(defn- eval-outcome [form]
  (try (m/eval form) :no-throw
       (catch Exception e (root-type-name e))))

(deftest non-ifn-callee-throws-cast-error
  (testing "a value-typed callee is boxed, so the method verifies and the cast throws"
    (doseq [form ['(1 2)                       ; boxed
                  '(true 2)                    ; a const Boolean converts to Magic.Constants instead
                  '(let [x (int 1)] (x 2))]]   ; value-typed, and not a literal
      (is (= "InvalidCastException" (eval-outcome form)) (pr-str form))))
  (testing "a reference-typed callee already behaved"
    (is (= "InvalidCastException" (eval-outcome '("s" 2)))))
  (testing "an IFn callee still runs"
    (is (= 20 (m/eval '([10 20] 1))))))
