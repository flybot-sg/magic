(ns magic.test.load
  (:require [clojure.test :refer [deftest is testing]]
            [clojure.string :as string]
            [magic.api :as api]
            [magic.test.common :refer [temp-dir]])
  (:import [System.IO Directory File Path]))

(defn- write-ns!
  "Write source for namespace sym into dir under the given extension, munging
  the namespace to a relative path the way the loader expects."
  [dir sym ext source]
  (let [relative (-> (str sym) (.Replace "-" "_") (.Replace "." "/"))
        path (Path/Combine dir (str relative ext))]
    (Directory/CreateDirectory (Path/GetDirectoryName path))
    (File/WriteAllText path source)
    path))

(defn- write-unloadable-dll! [dir sym ext]
  (let [path (Path/Combine dir (str (.Replace (str sym) "-" "_") ext ".dll"))]
    (File/WriteAllText path "not an assembly")
    (File/SetLastWriteTime path (.AddMinutes System.DateTime/Now 1))
    path))

(defn- load-in [dir sym]
  (binding [*load-paths* [dir]]
    (-load (-> (str sym) (.Replace "-" "_") (.Replace "." "/")))))

(defn- root-cause [^Exception e]
  (if-let [inner (.InnerException e)]
    (recur inner)
    e))

(defn- root-message [^Exception e]
  (.Message (root-cause e)))

(deftest loads-cljr-source
  (let [dir (temp-dir)
        sym (symbol (str "magic.test.tmp.plain" (gensym)))]
    (try
      (write-ns! dir sym ".cljr" (str "(ns " sym ")(def x :from-cljr)"))
      (load-in dir sym)
      (is (= :from-cljr @(ns-resolve (find-ns sym) 'x)))
      (finally (Directory/Delete dir true)))))

(deftest cljr-preferred-over-clj-and-cljc
  (testing "a .cljr file wins over .clj, as on ClojureCLR"
    (let [dir (temp-dir)
          sym (symbol (str "magic.test.tmp.overclj" (gensym)))]
      (try
        (write-ns! dir sym ".cljr" (str "(ns " sym ")(def w :cljr)"))
        (write-ns! dir sym ".clj" (str "(ns " sym ")(def w :clj)"))
        (load-in dir sym)
        (is (= :cljr @(ns-resolve (find-ns sym) 'w)))
        (finally (Directory/Delete dir true)))))
  (testing "a .cljr file wins over .cljc"
    (let [dir (temp-dir)
          sym (symbol (str "magic.test.tmp.overcljc" (gensym)))]
      (try
        (write-ns! dir sym ".cljr" (str "(ns " sym ")(def w :cljr)"))
        (write-ns! dir sym ".cljc" (str "(ns " sym ")(def w :cljc)"))
        (load-in dir sym)
        (is (= :cljr @(ns-resolve (find-ns sym) 'w)))
        (finally (Directory/Delete dir true))))))

(deftest cljc-preferred-over-clj
  (testing "a .cljc file wins over .clj, as on ClojureCLR"
    (let [dir (temp-dir)
          sym (symbol (str "magic.test.tmp.cljcoverclj" (gensym)))]
      (try
        (write-ns! dir sym ".cljc" (str "(ns " sym ")(def w :cljc)"))
        (write-ns! dir sym ".clj" (str "(ns " sym ")(def w :clj)"))
        (load-in dir sym)
        (is (= :cljc @(ns-resolve (find-ns sym) 'w)))
        (finally (Directory/Delete dir true))))))

(deftest assembly-is-paired-with-the-resolved-source
  (testing "a .clj.dll never stands in for the .cljc that resolved"
    (let [dir (temp-dir)
          sym (symbol (str "magic.test.tmp.unpaired" (gensym)))]
      (try
        (write-ns! dir sym ".cljc" (str "(ns " sym ")(def w :cljc)"))
        (write-unloadable-dll! dir sym ".clj")
        (load-in dir sym)
        (is (= :cljc @(ns-resolve (find-ns sym) 'w)))
        (finally (Directory/Delete dir true)))))
  (testing "the .cljc.dll still wins over the .cljc source when newer"
    (let [dir (temp-dir)
          sym (symbol (str "magic.test.tmp.paired" (gensym)))]
      (try
        (write-ns! dir sym ".cljc" (str "(ns " sym ")(def w :cljc)"))
        (write-unloadable-dll! dir sym ".cljc")
        (is (thrown? Exception (load-in dir sym)))
        (finally (Directory/Delete dir true))))))

;; the list is duplicated because build.clj compiles magic.api against the
;; previous clojure.core, so magic.api cannot read this one's copy
(deftest compile-and-load-agree-on-extension-precedence
  (testing "nos build compiles the file require would load"
    (is (= @#'api/source-extensions
           @#'clojure.core/source-extensions))))

(deftest emitted-assembly-names-are-the-names-load-probes
  (let [dir   (temp-dir)
        sym   'magic.test.tmp.probe
        names (map #(str (api/assembly-name (str sym) %) ".dll")
                   [".cljr" ".cljc" ".clj"])]
    (try
      (testing "each source extension gets its own assembly name"
        (is (= 3 (count (distinct names)))))
      (testing "and -load searches for exactly those"
        (let [msg (try (load-in dir sym) nil
                       (catch Exception e (root-message e)))]
          (is (string? msg))
          (doseq [n names]
            (is (string/includes? msg n)))))
      (finally (Directory/Delete dir true)))))

(deftest reader-conditionals-only-in-cljc
  (doseq [ext [".cljr" ".clj"]]
    (testing (str ext " names one platform, so a reader conditional is an error")
      (let [dir (temp-dir)
            sym (symbol (str "magic.test.tmp.cond" (gensym)))]
        (try
          (write-ns! dir sym ext
                     (str "(ns " sym ")(def v #?(:cljr :a :clj :b))"))
          (let [msg (try (load-in dir sym) nil
                         (catch Exception e (root-message e)))]
            (is (string? msg))
            (is (string/includes? msg "Conditional read not allowed")))
          (finally (Directory/Delete dir true))))))
  (testing "a .cljc file honours reader conditionals"
    (let [dir (temp-dir)
          sym (symbol (str "magic.test.tmp.condok" (gensym)))]
      (try
        (write-ns! dir sym ".cljc"
                   (str "(ns " sym ")(def v #?(:cljr :a :clj :b))"))
        (load-in dir sym)
        (is (= :a @(ns-resolve (find-ns sym) 'v)))
        (finally (Directory/Delete dir true))))))

(deftest missing-namespace-names-what-was-searched
  (let [dir (temp-dir)]
    (try
      (let [msg (try (load-in dir 'magic.test.tmp.absent) nil
                     (catch Exception e (root-message e)))]
        (is (string? msg))
        (is (string/includes? msg "Could not locate"))
        (testing "every candidate extension is listed"
          (doseq [candidate ["magic/test/tmp/absent.cljr"
                             "magic/test/tmp/absent.clj"
                             "magic/test/tmp/absent.cljc"
                             "magic.test.tmp.absent.clj.dll"
                             "magic.test.tmp.absent.cljc.dll"
                             "magic.test.tmp.absent.cljr.dll"]]
            (is (string/includes? msg candidate))))
        (testing "the embedded-resource source no longer masks the report"
          (is (not (string/includes? msg "embedded resources")))))
      (finally (Directory/Delete dir true)))))

(deftest reader-failure-does-not-truncate-silently
  (testing "an unreadable form raises instead of ending the compilation unit"
    (let [dir (temp-dir)
          sym (symbol (str "magic.test.tmp.badtag" (gensym)))]
      (try
        (write-ns! dir sym ".clj"
                   (str "(ns " sym ")(def x #unknown/tag 1)(def after :present)"))
        (let [msg (try (load-in dir sym) nil
                       (catch Exception e (root-message e)))]
          (is (string? msg))
          (is (string/includes? msg "unknown/tag")))
        (finally (Directory/Delete dir true))))))

(deftest top-level-nil-does-not-end-the-unit
  (testing "forms after a top-level nil still compile"
    (let [dir (temp-dir)
          sym (symbol (str "magic.test.tmp.nilmid" (gensym)))]
      (try
        (write-ns! dir sym ".clj"
                   (str "(ns " sym ")(def a 1)\nnil\n(def b 2)"))
        (load-in dir sym)
        (is (= 1 @(ns-resolve (find-ns sym) 'a)))
        (is (= 2 @(ns-resolve (find-ns sym) 'b)))
        (finally (Directory/Delete dir true))))))

(defn- eval-thrown [form]
  (try (api/eval form) nil
       (catch Exception e e)))

(deftest eval-of-a-form-that-only-throws
  (doseq [form '[(throw (InvalidOperationException. "boom"))
                 (let [] (throw (InvalidOperationException. "boom")))
                 (when true (throw (InvalidOperationException. "boom")))
                 (if (string? (str))
                   (throw (InvalidOperationException. "boom"))
                   (throw (InvalidOperationException. "boom")))
                 (loop [] (throw (InvalidOperationException. "boom")))
                 (letfn [(f [] 1)] (throw (InvalidOperationException. "boom")))
                 (try (throw (InvalidOperationException. "boom")) (finally nil))
                 (if (string? (str)) (throw (InvalidOperationException. "boom")) 1)]]
    (testing (pr-str form)
      (let [e (eval-thrown form)]
        (is (= InvalidOperationException (type e)))
        (is (= "boom" (some-> e .Message))))))
  (testing "a form with a value still returns it, boxed as its own type"
    (is (= [[Int64 3] [Int32 1] [Double 1.5] [Boolean true] [Char \a] [DateTime (DateTime. 0)]]
           (map (comp (juxt type identity) api/eval)
                '[(+ 1 2) (int 1) 1.5 true \a (DateTime. 0)])))
    (is (= :caught (api/eval '(try (throw (InvalidOperationException. "boom"))
                                   (catch InvalidOperationException _ :caught))))))
  (testing "a void call still returns nil"
    (is (nil? (api/eval '(System.Console/Write ""))))))

(deftest eval-lets-runtime-errors-through
  (testing "a host exception keeps its type"
    (is (= ArgumentOutOfRangeException
           (type (eval-thrown '(clojure.lang.RT/nth [] 3))))))
  (testing "an ex-info keeps its message and data"
    (let [e (eval-thrown '(throw (ex-info "boom" {:a 1})))]
      (is (= [clojure.lang.ExceptionInfo "boom" {:a 1}]
             [(type e) (some-> e .Message) (ex-data e)]))))
  (testing "the stack trace keeps the throwing fn's frame"
    (let [e (eval-thrown '((fn thrower [] (clojure.lang.RT/nth [] 3))))]
      (is (string/includes? (str (some-> e .StackTrace)) "$thrower")))))

(defn- at-7-3 [form]
  (with-meta form {:line 7 :column 3}))

(defn- syntax-error-at [line column]
  {:clojure.error/phase :compile-syntax-check :clojure.error/source "a.clj"
   :clojure.error/line line :clojure.error/column column})

(defmacro bad-location []
  (throw (ex-info "bad location" {:file 1 :line "x" :column :y})))

(deftest eval-wraps-compile-errors
  (binding [*file* "a.clj"]
    (testing "a form without a location takes the enclosing one"
      (let [e (with-bindings {clojure.lang.Compiler/LineVar   (int 5)
                              clojure.lang.Compiler/ColumnVar (int 1)}
                (eval-thrown 'bar))]
        (is (= clojure.lang.Compiler+CompilerException (type e)))
        (is (= (syntax-error-at 5 1) (ex-data e)))
        (is (= "Unable to resolve symbol: bar" (ex-message (ex-cause e))))))
    (testing "the form's location"
      (let [e (eval-thrown (at-7-3 '(if)))]
        (is (= (syntax-error-at 7 3) (ex-data e)))
        (is (= "Wrong number of args to if, had: 0" (ex-message (ex-cause e))))))
    (testing "a stdlib CompilerException is rethrown as is, at the form's location"
      (let [e (eval-thrown (at-7-3 '(defrecord BadFields ["x"])))]
        (is (= clojure.lang.Compiler+CompilerException (type e)))
        (is (= (syntax-error-at 7 3) (ex-data e)))
        (is (string/starts-with? (str (ex-message (ex-cause e)))
                                 "defrecord and deftype fields must be symbols"))
        (is (string/includes? (str (some-> e .StackTrace)) "$validate-fields"))))
    (testing "a location in the cause's ex-data of the wrong type gives way to the form's"
      (let [e (eval-thrown (at-7-3 '(magic.test.load/bad-location)))]
        (is (= (syntax-error-at 7 3) (ex-data e)))
        (is (= ["bad location" {:file 1 :line "x" :column :y}]
               [(ex-message (ex-cause e)) (ex-data (ex-cause e))]))))
    (testing "a do's sub-form without a location of its own takes the do's"
      (let [e (eval-thrown (at-7-3 '(do 1 bar)))]
        (is (= (syntax-error-at 7 3) (ex-data e)))
        (is (= "Unable to resolve symbol: bar" (ex-message (ex-cause e))))))
    (testing "a macro's error, until macroexpansion errors get their own phases"
      (let [e (eval-thrown (at-7-3 '(let [x])))]
        (is (= (syntax-error-at 7 3) (ex-data e)))
        (is (= ArgumentException (type (ex-cause e))))
        (is (string/starts-with? (str (ex-message (ex-cause e)))
                                 "let requires an even number of forms"))))))

(deftest load-string-evaluates-every-form
  (is (= 3 (load-string "(def magic-test-load-string 1) (+ 1 2)")))
  (is (= 1 @(resolve 'magic-test-load-string)))
  (testing "an in-ns inside the string does not leak"
    (let [before *ns*]
      (load-string "(in-ns 'magic.test.tmp.load-string)")
      (is (= before *ns*)))))

(defn- dynamic-assemblies []
  (count (filter #(.IsDynamic ^System.Reflection.Assembly %)
                 (.GetAssemblies AppDomain/CurrentDomain))))

(deftest load-string-compiles-into-one-assembly
  (let [before (dynamic-assemblies)]
    (load-string "(def magic-test-one-a 1) (defn magic-test-one-f [] magic-test-one-a) (magic-test-one-f)")
    (is (= 1 (- (dynamic-assemblies) before)))))

(deftest load-file-binds-file-to-the-path-as-given
  (let [dir  (temp-dir)
        path (str dir "/./loaded.clj")]
    (try
      (File/WriteAllText path "(def ignored 1)\n*file*")
      (testing "not the normalised full path, nor #eval#"
        (is (= path (load-file path))))
      (finally (Directory/Delete dir true)))))

(deftest load-file-names-a-missing-file
  (is (thrown-with-msg? System.IO.FileNotFoundException
                        #"Cannot find file to load: magic-test-absent\.clj"
                        (load-file "magic-test-absent.clj"))))

(deftest load-file-reader-conditionals-only-in-cljc
  (let [dir (temp-dir)]
    (try
      (doseq [ext [".cljc" ".clj"]]
        (File/WriteAllText (Path/Combine dir (str "cond" ext)) "#?(:cljr :a :clj :b)"))
      (is (= :a (load-file (Path/Combine dir "cond.cljc"))))
      (is (string/includes? (try (load-file (Path/Combine dir "cond.clj")) nil
                                 (catch Exception e (root-message e)))
                            "Conditional read not allowed"))
      (finally (Directory/Delete dir true)))))

(deftest load-file-reports-the-failing-line
  (let [dir  (temp-dir)
        path (Path/Combine dir "fails.clj")]
    (try
      (File/WriteAllText path "(def a 1)\n\n(throw (Exception. \"boom\"))")
      (let [e (try (load-file path) nil
                   (catch clojure.lang.Compiler+CompilerException e e))]
        (is (= [Exception "boom"] [(type (ex-cause e)) (ex-message (ex-cause e))]))
        (is (= {:clojure.error/phase :execution :clojure.error/source path
                :clojure.error/line 3 :clojure.error/column 1}
               (ex-data e))))
      (finally (Directory/Delete dir true)))))

(deftest load-file-reports-a-compile-error-as-compile-syntax-check
  (let [dir  (temp-dir)
        path (Path/Combine dir "badif.clj")]
    (try
      (File/WriteAllText path "(def a 1)\n\n(def b 2)\n(defn g [] (if))")
      (let [e (try (load-file path) nil
                   (catch clojure.lang.Compiler+CompilerException e e))]
        ;; the analyzer's own location for the if
        (is (= {:clojure.error/phase :compile-syntax-check :clojure.error/source path
                :clojure.error/line 4 :clojure.error/column 13}
               (ex-data e)))
        (is (= "Wrong number of args to if, had: 0" (ex-message (ex-cause e)))))
      (finally (Directory/Delete dir true)))))

(deftest load-file-reports-a-read-error-as-read-source
  (let [dir  (temp-dir)
        path (Path/Combine dir "unreadable.clj")]
    (try
      (File/WriteAllText path "(def a 1)\n(def b")
      (let [e (try (load-file path) nil
                   (catch clojure.lang.Compiler+CompilerException e e))]
        (is (= {:clojure.error/phase :read-source :clojure.error/source path
                :clojure.error/line 2 :clojure.error/column 7}
               (ex-data e))))
      (finally (Directory/Delete dir true)))))

(deftest a-source-file-set!s-unchecked-math-for-itself
  (testing "compiled, as the bootstrap compiles one unit after another"
    (let [dir (temp-dir)
          root-sym (symbol (str "magic.test.tmp.rootmath" (gensym)))
          reader-sym (symbol (str "magic.test.tmp.readmath" (gensym)))
          readers *data-readers*]
      (try
        (write-ns! dir root-sym ".clj"
                   (str "(ns " root-sym ")(set! *unchecked-math* true)"
                        "(set! *data-readers* {'magic.test/tag identity})"))
        (write-ns! dir reader-sym ".clj"
                   (str "(ns " reader-sym ")(def seen [*unchecked-math* *data-readers*])"))
        (binding [*load-paths* [dir] *compile-path* dir *compile-files* true]
          (api/compile-namespace root-sym {:suppress-print-forms true})
          (api/compile-namespace reader-sym {:suppress-print-forms true}))
        (is (= [false readers] @(ns-resolve (find-ns reader-sym) 'seen)))
        (is (= [false readers] [*unchecked-math* *data-readers*]))
        (finally (Directory/Delete dir true))))))

(defn compile-units!
  [dir syms]
  (binding [*load-paths* [dir] *compile-path* dir *compile-files* true]
    (doseq [sym syms]
      (api/compile-namespace sym {:suppress-print-forms true}))))

(deftest units-of-one-namespace-eval-within-one-load
  (testing "as core_print and core_proxy, compiled by one build script"
    (let [dir (temp-dir)
          ns-sym (symbol (str "magic.test.tmp.evalns" (gensym)))
          part-syms (repeatedly 2 #(symbol (str "magic.test.tmp.evalpart" (gensym))))]
      (try
        (write-ns! dir ns-sym ".clj" (str "(ns " ns-sym ")"))
        (doseq [[part-sym v] (map vector part-syms '[x y])]
          (write-ns! dir part-sym ".clj"
                     (str "(in-ns '" ns-sym ")(def " v " (eval '(+ 1 2)))")))
        (load-string (pr-str `(compile-units! ~dir (quote ~(cons ns-sym part-syms)))))
        (is (= [3 3] [@(ns-resolve ns-sym 'x) @(ns-resolve ns-sym 'y)]))
        (finally (Directory/Delete dir true))))))

(deftest compile-file-runs-a-top-level-void-call
  (let [dir (temp-dir)
        sym (symbol (str "magic.test.tmp.voidcall" (gensym)))]
    (try
      (write-ns! dir sym ".clj"
                 (str "(ns " sym ")\n(def calls (System.Collections.ArrayList.))\n"
                      "(.Insert ^System.Collections.ArrayList calls 0 :called)"))
      (compile-units! dir [sym])
      (is (= [:called] (vec @(ns-resolve sym 'calls))))
      (finally (Directory/Delete dir true)))))

(defn- relative-to
  [dir path]
  (subs path (inc (count dir))))

(defn- unit-compile-error
  "Compile a unit of source after its ns form: [path relative-path e] of the
   CompilerException e it throws."
  [source]
  (let [dir  (temp-dir)
        sym  (symbol (str "magic.test.tmp.unit" (gensym)))
        path (write-ns! dir sym ".clj" (str "(ns " sym ")\n" source))]
    (try
      (binding [*load-paths* [dir] *compile-path* dir *compile-files* true]
        (api/compile-namespace sym {:suppress-print-forms true}))
      nil
      (catch clojure.lang.Compiler+CompilerException e [path (relative-to dir path) e])
      (finally (Directory/Delete dir true)))))

(deftest compile-file-reports-where-a-unit-failed
  (let [[path _ e] (unit-compile-error "(def a 1)\n(throw (Exception. \"boom\"))")]
    (is (= {:clojure.error/phase :execution :clojure.error/source path
            :clojure.error/line 3 :clojure.error/column 2}
           (ex-data e)))
    ;; compile-file runs the form's void method through an Action, not eval's Func
    (is (= [Exception "boom"] [(type (ex-cause e)) (ex-message (ex-cause e))])))
  ;; a compile error takes compile-file's *file*, relative to the load path
  (let [[_ source e] (unit-compile-error "(def a 1)\n(defn f [] (undefined-sym 1))")]
    (is (= {:clojure.error/phase :compile-syntax-check :clojure.error/source source
            :clojure.error/line 3 :clojure.error/column 2}
           (ex-data e)))
    (is (= "Unable to resolve symbol: undefined-sym" (ex-message (ex-cause e))))))

(deftest compile-file-reports-where-a-required-unit-failed
  (let [dir      (temp-dir)
        root-sym (symbol (str "magic.test.tmp.requiring" (gensym)))
        dep-sym  (symbol (str "magic.test.tmp.failing" (gensym)))
        dep-path (write-ns! dir dep-sym ".clj" (str "(ns " dep-sym ")\n(undefined-sym 1)"))]
    (try
      (write-ns! dir root-sym ".clj" (str "(ns " root-sym " (:require " dep-sym "))"))
      (let [e (try (binding [*load-paths* [dir] *compile-path* dir]
                     (compile root-sym))
                   nil
                   (catch clojure.lang.Compiler+CompilerException e e))]
        (is (= {:clojure.error/phase :compile-syntax-check :clojure.error/source (relative-to dir dep-path)
                :clojure.error/line 2 :clojure.error/column 2}
               (ex-data e))))
      (finally (Directory/Delete dir true)))))

(deftest nested-load-reports-the-innermost-file
  (let [dir   (temp-dir)
        inner (symbol (str "magic.test.tmp.inner" (gensym)))
        outer (symbol (str "magic.test.tmp.outer" (gensym)))]
    (try
      (let [inner-path (write-ns! dir inner ".clj"
                                  (str "(ns " inner ")\n\n(def ok 1)\n(clojure.lang.RT/nth [] 3)\n"))
            _          (write-ns! dir outer ".clj" (str "(ns " outer ")\n(require '" inner ")\n"))
            e          (try (load-in dir outer) nil
                            (catch Exception e e))]
        (is (= clojure.lang.Compiler+CompilerException (type e)))
        (is (= [:execution inner-path 4]
               (map (ex-data e) [:clojure.error/phase :clojure.error/source :clojure.error/line])))
        (is (= ArgumentOutOfRangeException (type (ex-cause e)))))
      (finally (Directory/Delete dir true)))))
