(ns magic.test.stdlib
  (:require [clojure.test :refer [deftest are testing]]
            [clojure.main :as main]
            [clojure.repl :as repl]
            [clojure.core.server :as server]
            [clojure.string :as str]
            [magic.test.common :refer [nos temp-dir]])
  (:import [clojure.lang Compiler+CompilerException]))

;;; symbol (1.10): arity-1 works on strings, keywords, and vars

(deftest test-symbol
  (are [expected expr] (= expected expr)
    'already-a-symbol (symbol 'already-a-symbol)
    'plain-string (symbol "plain-string")
    'kw (symbol :kw)
    'ns/kw (symbol :ns/kw)
    'clojure.core/map (symbol #'clojure.core/map)))

(deftest test-symbol-no-conversion
  (clojure.test/is (thrown? ArgumentException (magic.api/eval '(symbol 1)))))

;;; read+string (1.10)

(defn- lntr [^String s]
  (clojure.lang.LineNumberingTextReader. (System.IO.StringReader. s)))

(deftest test-read+string
  ;; two reads from one reader also prove capture resets between calls
  (let [rdr (lntr "(+ 1 2) foo")]
    (clojure.test/is (= ['(+ 1 2) "(+ 1 2)"] (read+string rdr false nil)))
    (clojure.test/is (= ['foo "foo"] (read+string rdr false nil))))
  (testing "opts arity (read-cond)"
    (let [rdr (lntr "42")]
      (clojure.test/is (= [42 "42"] (read+string {:eof nil} rdr))))))

;;; PrintWriter-on (1.10)

(deftest test-printwriter-on
  (let [acc    (atom [])
        closed (atom false)
        w      (PrintWriter-on (fn [s] (swap! acc conj s))
                               (fn [] (reset! closed true)))]
    (.Write w "hello ")
    (.Write w "world")
    (clojure.test/is (= [] @acc) "nothing emitted before flush")
    (.Flush w)
    (clojure.test/is (= ["hello world"] @acc))
    (.Write w "more")
    (.Close w)
    (clojure.test/is (= ["hello world" "more"] @acc) "close flushes the buffer")
    (clojure.test/is (true? @closed) "close-fn called"))
  (testing "nil close-fn is allowed"
    (let [acc (atom [])
          w   (PrintWriter-on (fn [s] (swap! acc conj s)) nil)]
      (.Write w "x")
      (.Close w)
      (clojure.test/is (= ["x"] @acc)))))

;;; tap> / add-tap / remove-tap (1.10)

(deftest test-tap
  (let [seen (atom [])
        f (fn [x] (swap! seen conj x))]
    (clojure.test/is (nil? (add-tap f)))
    (clojure.test/is (true? (tap> 42)))
    (clojure.test/is (true? (tap> nil)))
    (System.Threading.Thread/Sleep 500)
    (clojure.test/is (nil? (remove-tap f)))
    (clojure.test/is (= [42 nil] @seen))
    (testing "removed tap no longer receives values"
      (reset! seen [])
      (tap> :after-remove)
      (System.Threading.Thread/Sleep 200)
      (clojure.test/is (= [] @seen)))))

(deftest test-future-cancel
  (testing "a blocked future is interrupted and reports cancelled"
    (let [f (future (System.Threading.Thread/Sleep 10000) :done)]
      (clojure.test/is (true? (future-cancel f)))
      (clojure.test/is (true? (future-cancelled? f)))
      (clojure.test/is (thrown? clojure.lang.FutureAbortedException @f))))
  (testing "a finished future cannot be cancelled"
    (let [f (future :done)]
      (clojure.test/is (= :done @f))
      (clojure.test/is (false? (future-cancel f)))
      (clojure.test/is (false? (future-cancelled? f))))))

;;; Throwable->map (1.10 shape): conditional :message/:cause, :phase key,
;;; declaring-type class symbol. Stack traces differ from ClojureCLR, so we
;;; assert explicit values on the stable keys.

(deftest test-throwable->map-shape
  ;; phase-present chain: one assertion over all the stable keys at once
  (let [inner (ex-info "inner boom" {:a 1})
        outer (ex-info "outer boom" {:clojure.error/phase :execution} inner)
        m     (Throwable->map outer)]
    (clojure.test/is
     (= {:cause     "inner boom"                       ; root-cause message
         :phase     :execution                         ; from the top ex-data
         :data      {:a 1}                              ; root-cause ex-data
         :types     ['clojure.lang.ExceptionInfo 'clojure.lang.ExceptionInfo]
         :messages  ["outer boom" "inner boom"]         ; outermost-first
         :datas     [{:clojure.error/phase :execution} {:a 1}]}
        {:cause    (:cause m)
         :phase    (:phase m)
         :data     (:data m)
         :types    (mapv :type (:via m))
         :messages (mapv :message (:via m))
         :datas    (mapv :data (:via m))}))))

(deftest test-throwable->map-no-phase
  ;; the :phase when-let nil branch: key is omitted, not nil
  (clojure.test/is
   (false? (contains? (Throwable->map (ex-info "plain" {:k :v})) :phase))))

(deftest test-throwable->map-frame-declaring-type
  ;; stack frames carry the method's declaring type, never the StackFrame type;
  ;; the exception must be thrown for the CLR to populate its stack trace
  (let [ex    (try (throw (ex-info "e" {})) (catch System.Exception e e))
        frame (first (:trace (Throwable->map ex)))]
    (clojure.test/is
     (and (= 4 (count frame))
          (symbol? (first frame))
          (not= 'System.Diagnostics.StackFrame (first frame))))))

;;; ex-triage / ex-str (1.10). These mirror clojure.test-clojure.main from
;;; ClojureCLR: an unthrown exception already has an empty stack trace, which
;;; makes the whole triage deterministic (no flaky :symbol/:source/:line).

(deftest test-null-stack-error-reporting
  (let [e       (ArgumentException. "xyz")
        tr-data (main/ex-triage (Throwable->map e))]
    (clojure.test/is
     (= {:clojure.error/phase :execution
         :clojure.error/class 'System.ArgumentException
         :clojure.error/cause "xyz"}
        tr-data))
    (clojure.test/is
     (= "Execution error (ArgumentException) at (REPL:1).\nxyz\n"
        (main/ex-str tr-data)))))

;;; CompilerException through MAGIC's own clojure.main and stdlib; the class itself is upstream's to test.

(deftest test-compiler-exception-triage
  (let [tr-data (main/ex-triage
                 (Throwable->map (Compiler+CompilerException. "a.clj" 1 2 (ArgumentException. "xyz"))))]
    (clojure.test/is
     (= {:clojure.error/phase  :compile-syntax-check
         :clojure.error/source "a.clj"
         :clojure.error/path   "a.clj"
         :clojure.error/line   1
         :clojure.error/column 2
         :clojure.error/class  'System.ArgumentException
         :clojure.error/cause  "xyz"}
        tr-data))
    (clojure.test/is
     (= "Syntax error (ArgumentException) compiling at (a.clj:1:2).\nxyz\n"
        (main/ex-str tr-data)))))

(defn- thrown-message-data-cause [thunk]
  (when-let [e (try (thunk) nil (catch Exception e e))]
    [(.Message e) (ex-data e) (some-> e .InnerException .Message)]))

(deftest test-stdlib-throws-compiler-exception
  (with-bindings {#'*file*                        "a.clj"
                  #'*ns*                          (the-ns 'magic.test.stdlib)
                  clojure.lang.Compiler/LineVar   (int 3)
                  clojure.lang.Compiler/ColumnVar (int 4)}
    (clojure.test/are [thunk cause-msg]
      (= ["Syntax error compiling at (a.clj:3:4)."
          {:clojure.error/phase :compile-syntax-check :clojure.error/source "a.clj"
           :clojure.error/line 3 :clojure.error/column 4}
          cause-msg]
         (thrown-message-data-cause thunk))
      #(require)
      "Nothing specified to load"

      ;; MAGIC analyzes deftype as a special form, so call its field check
      #(#'clojure.core/validate-fields ["a"] 'T)
      "defrecord and deftype fields must be symbols, magic.test.stdlib.T had: a")))

(deftest test-root-cause-compiler-exception-source
  (let [cause   (Exception. "cause")
        no-file (Compiler+CompilerException. "NO_SOURCE_FILE" 1 2 cause)
        file    (Compiler+CompilerException. "a.clj" 1 2 cause)]
    (testing "skips CompilerException with NO_SOURCE_FILE"
      (clojure.test/is (identical? cause (main/root-cause no-file)))
      (clojure.test/is (identical? cause (repl/root-cause no-file))))
    (testing "stops at CompilerException with a source file"
      (clojure.test/is (identical? file (main/root-cause file)))
      (clojure.test/is (identical? file (repl/root-cause file))))))

(deftest test-java-loc->source
  (clojure.test/are [c m out]
    (= out (#'main/java-loc->source c m))
    'user$eval1                'invokeStatic 'user/eval1
    'div$go                    'invokeStatic 'div/go
    'user$eval186$fn__187      'invoke       'user/eval186$fn
    'user$ok_fn$broken_fn__164 'invoke       'user/ok-fn$broken-fn
    'clojure.lang.Numbers      'divide       'clojure.lang.Numbers/divide))

;;; renumbering-read (1.10): re-read forms get stable :line metadata. The
;;; passed line-number wins unless the form carries explicit :line (with
;;; eval-file, or a line differing from the reader's pre-read position).

(deftest test-renumbering-read
  (clojure.test/are [s line-in line-out]
    (= line-out (-> (main/renumbering-read nil (lntr s) line-in) meta :line))
    "(let [x 1] x)"                                       100 100
    "^{:line 20 :clojure.core/eval-file \"a/b.clj\"} (let [x 1] x)" 100 20
    "^{:line 20} (let [x 1] x)"                           100 20))

;;; report-error and --report (1.10.1). clojure.main/main reports an uncaught
;;; exception and exits 1, so the exit is checked in a child nos.

(deftest test-report-error-targets
  (let [e      (ArgumentException. "xyz")
        report #(let [w (System.IO.StringWriter.)]
                  (binding [*err* w] (main/report-error e :target %))
                  (str w))]
    (clojure.test/is (= "" (report "none")))
    (clojure.test/is
     (.EndsWith (report "stderr")
                (str "Execution error (ArgumentException) at (REPL:1).\nxyz\n"
                     Environment/NewLine)))))

(deftest test-main-reports-uncaught-exception
  (let [dir (temp-dir)]
    (try
      (let [{:keys [exit err]} (nos dir "--report" "stderr" "-m" "magic.test.tmp.missing")]
        (clojure.test/is (= 1 exit))
        (clojure.test/is (.StartsWith err "{:clojure.main/message"))
        (clojure.test/is (.Contains err "Execution error (FileNotFoundException)"))
        (clojure.test/is (not (.Contains err "Unhandled Exception"))))
      (finally (System.IO.Directory/Delete dir true)))))

;;; load-script: a path starting with @ or @/ is found on the load path

(deftest test-load-script-resource
  (let [dir (temp-dir)]
    (try
      (doseq [prefix ["@" "@/"]
              :let   [sym  (symbol (str "magic.test.tmp.script" (gensym)))
                      file (str "script" (gensym) ".clj")]]
        (System.IO.File/WriteAllText (System.IO.Path/Combine dir file)
                                     (str "(ns " sym ")(def loaded :yes)"))
        (binding [*load-paths* [dir]]
          (main/load-script (str prefix file)))
        (clojure.test/is (= :yes @(ns-resolve (find-ns sym) 'loaded)) prefix))
      (finally (System.IO.Directory/Delete dir true)))))

;;; prepl / io-prepl (1.10). Neither Clojure nor ClojureCLR unit-tests these,
;;; so we drive prepl in-process over a string reader and assert the out-fn
;;; messages. prepl calls eval, so it runs only under Mono/nostrand, never
;;; under IL2CPP AOT; hence no smoke regression. remote-prepl is pure socket
;;; forwarding (a live socket pair) and is not unit-tested here.

(deftest test-prepl-eval
  (let [out (atom [])]
    (server/prepl (lntr "(+ 1 2)") #(swap! out conj %))
    (clojure.test/is
     (= [{:tag :ret :val 3 :ns "user" :form "(+ 1 2)"}]
        (mapv #(dissoc % :ms) @out)))))

(deftest test-prepl-exception
  ;; any eval failure is reported as one error-shaped :ret carrying ex->data
  (let [out (atom [])]
    (server/prepl (lntr "(/ 1 0)") #(swap! out conj %))
    (let [{:keys [tag exception val]} (first @out)]
      (clojure.test/is
       (and (= :ret tag)
            (true? exception)
            (= :execution (:phase val))
            (string? (:cause val)))))))

(deftest test-io-prepl
  ;; default valf is pr-str, so :ret :val 3 is printed as the string "3"
  (let [sw (System.IO.StringWriter.)]
    (binding [*in* (lntr "(+ 1 2)") *out* sw]
      (server/io-prepl))
    (clojure.test/is (.Contains (str sw) ":val \"3\""))))

;;; defprotocol :extend-via-metadata (1.10). Dispatch order is direct
;;; definitions (deftype/reify/defrecord), then metadata under the
;;; fully-qualified protocol-fn symbol, then the external extend table.

(defprotocol Widget
  :extend-via-metadata true
  (widget-name [w]))

(defprotocol Gadget
  (gadget-name [g]))

(extend-protocol Widget
  System.String
  (widget-name [_] :extend-table))

(extend-protocol Gadget
  Object
  (gadget-name [_] :extend-table))

(deftype DirectWidget []
  Widget
  (widget-name [_] :direct))

(deftest test-extend-via-metadata-uses-metadata
  (clojure.test/is
   (= :from-meta
      (widget-name (with-meta {} {`widget-name (fn [_] :from-meta)})))))

(deftest test-extend-via-metadata-falls-through-to-extend-table
  ;; no metadata: dispatch continues to the external extension
  (clojure.test/is (= :extend-table (widget-name "s"))))

(deftest test-extend-via-metadata-direct-def-dispatches
  (clojure.test/is (= :direct (widget-name (DirectWidget.)))))

(deftest test-metadata-ignored-without-opt
  ;; Gadget did not opt in, so metadata is not consulted
  (clojure.test/is
   (= :extend-table
      (gadget-name (with-meta {} {`gadget-name (fn [_] :from-meta)})))))

(deftest test-extend-via-metadata-datafiable
  ;; the shipped Datafiable protocol opts in; mirror the issue repro
  (clojure.test/is
   (= :from-meta
      (clojure.core.protocols/datafy
       (with-meta {} {`clojure.core.protocols/datafy (fn [_] :from-meta)})))))

;;; spit: a write truncates, :append appends (JVM-verified expected values)

(defn- with-spit-file [f]
  (let [path (System.IO.Path/Combine (System.IO.Path/GetTempPath)
                                     (str (gensym "magic-spit-test") ".txt"))]
    (try (f path)
         (finally (System.IO.File/Delete path)))))

(deftest test-spit-truncates
  (with-spit-file
    (fn [path]
      (spit path "DATA-PRESENT")
      (spit path "AB")
      (clojure.test/is (= "AB" (slurp path))))))

(deftest test-spit-empty-clears
  (with-spit-file
    (fn [path]
      (spit path "DATA-PRESENT")
      (spit path nil)
      (clojure.test/is (= "" (slurp path))))))

(deftest test-spit-append
  (with-spit-file
    (fn [path]
      (spit path "AAA")
      (spit path "BBB" :append true)
      (clojure.test/is (= "AAABBB" (slurp path))))))

(deftest test-spit-file-mode-still-wins
  (with-spit-file
    (fn [path]
      (spit path "AAA")
      (spit path "BBB" :file-mode System.IO.FileMode/Append)
      (clojure.test/is (= "AAABBB" (slurp path))))))

;;; #object[...] carries the qualified type name, as (.getName c) does on the JVM

(defn- object-tag [o]
  (second (re-find #"^#object\[(\S+) " (pr-str o))))

(deftest test-print-tagged-object-qualified-name
  (clojure.test/is (= "System.Text.StringBuilder" (object-tag (System.Text.StringBuilder.))))
  (clojure.test/is (= "clojure.lang.Atom" (object-tag (atom 1)))))

;;; #error carries the :message value, not just the label

(deftest test-print-throwable-message
  (clojure.test/is (= "\"boom\""
                      (second (re-find #"\n   :message (\S+)\n"
                                       (pr-str (ex-info "boom" {:a 1})))))))

;;; defn records a qualified arglist :tag, as (.getName c) does on the JVM

(defn tagged-fn ^StringBuilder [] (System.Text.StringBuilder.))

(deftest test-defn-arglist-tag-qualified
  (clojure.test/is (= 'System.Text.StringBuilder
                      (:tag (meta (first (:arglists (meta #'tagged-fn))))))))

;;; sort carries the collection's metadata (1.10, CLJ-2417)

(deftest test-sort-retains-meta
  (clojure.test/is (= {:x 1} (meta (sort (with-meta [3 1 2] {:x 1})))))
  (clojure.test/is (= [1 2 3] (sort [3 1 2]))))

;;; namespace maps print in the map's own key order (1.10, CLJ-2469)

(deftest test-namespace-map-key-order
  (binding [*print-namespace-maps* true]
    (clojure.test/is (= "#:a{:k0 0, :k1 1, :k2 2, :k3 3, :k4 4, :k5 5, :k6 6, :k7 7, :k8 8, :k9 9}"
                        (pr-str (array-map :a/k0 0 :a/k1 1 :a/k2 2 :a/k3 3 :a/k4 4
                                           :a/k5 5 :a/k6 6 :a/k7 7 :a/k8 8 :a/k9 9))))
    (clojure.test/is (= "{:x 1, :a/y 2}"
                        (pr-str (array-map :x 1 :a/y 2)))
                     "an unqualified key blocks the lift")))

;;; pprint writes collection metadata under *print-meta* (1.10, CLJ-1445)

(deftest test-pprint-print-meta
  (require 'clojure.pprint)
  (let [pp (resolve 'clojure.pprint/pprint)]
    (binding [*print-meta* true]
      (clojure.test/is (= "^{:x 1} [1 2]\n" (with-out-str (pp (with-meta [1 2] {:x 1})))))
      (clojure.test/is (= "^{:x 1} #{1}\n" (with-out-str (pp (with-meta #{1} {:x 1}))))))
    (clojure.test/is (= "[1 2]\n" (with-out-str (pp (with-meta [1 2] {:x 1}))))
                     "no metadata written when *print-meta* is false")))

;;; doc prints a special form's docstring once (1.10, CLJ-2295)

(deftest test-doc-special-form-once
  (require 'clojure.repl)
  (let [out (with-out-str (eval '(clojure.repl/doc if)))]
    (clojure.test/is (= 1 (count (re-seq #"Evaluates test" out))))))

;;; re-matches and groups

(deftest test-re-matches
  (testing "matches the whole string"
    (clojure.test/are [expected re s] (= expected (re-matches re s))
      "a" #"a" "a"
      nil #"a" "a\n"
      nil #"x*$" "x\n"
      nil #"a|b" "ab"
      "ab" #"a|ab" "ab"
      "A" #"(?i)a" "A"
      "a" #"(?x)a # trailing comment" "a"
      nil #"(?x)a # trailing comment" "a\n"))
  (testing "a group that did not participate is nil, one that matched empty is \"\""
    (clojure.test/is (= ["b" nil "b"] (re-matches #"(a)|(b)" "b")))
    (clojure.test/is (= ["b" ""] (re-matches #"(a*)b" "b")))
    (clojure.test/is (= ["b" nil] (re-find #"(a)?b" "b")))
    (clojure.test/is (= "nil" (str/replace "b" #"(a)?b" (fn [[_ g]] (pr-str g))))))
  (testing "replace and replace-first pass the groups re-find returns"
    (let [re #"(?<y>\d+)-(\d+)|(x)"
          groups (fn [replace-fn]
                   (let [seen (atom nil)]
                     (replace-fn "12-34" re (fn [g] (reset! seen g) ""))
                     @seen))]
      (clojure.test/is (= (re-find re "12-34") (groups str/replace)))
      (clojure.test/is (= (re-find re "12-34") (groups str/replace-first))))))

;;; parse-long (1.11)

(deftest test-parse-long
  (testing "digits with an optional sign"
    (clojure.test/are [expected s] (= expected (parse-long s))
      12 "+12"
      Int64/MaxValue "9223372036854775807"
      Int64/MinValue "-9223372036854775808"))
  (testing "rejected"
    (clojure.test/are [s] (nil? (parse-long s))
      "" "+" "1,000" "4.2"
      "9223372036854775808"
      " 42" "42 "
      "١٢"))
  (testing "a trailing NUL is accepted"
    (clojure.test/is (= 42 (parse-long "42\u0000"))))
  (testing "a non-string throws"
    ;; InvalidCastException from the ^String hint, not the JVM's ArgumentException
    (clojure.test/is (thrown? Exception (parse-long 42)))))

;;; parse-double (1.11)

(deftest test-parse-double
  (testing "decimal floats, with an optional d/f suffix"
    (clojure.test/are [expected s] (= expected (parse-double s))
      1.0 "1"
      5.6 "+5.6"
      -8.7 "-8.7"
      0.5 ".5"
      5.0 "5."
      100000.0 "1e5"
      568.51 "56851E-2"
      1.0 "1d"
      1.5 "1.5F"
      0.0 "4.9e-325"))
  (testing "surrounding chars up to U+0020 are trimmed"
    (clojure.test/are [s] (= 1.5 (parse-double s))
      " 1.5 " "1.5\u0000" "\u00011.5\u0001"))
  (testing "overflow is infinite"
    (clojure.test/are [expected s] (= expected (parse-double s))
      Double/PositiveInfinity "1e400"
      Double/NegativeInfinity "-1e400"))
  (testing "NaN and Infinity, case-sensitive, with an optional sign"
    (clojure.test/are [s] (Double/IsNaN (parse-double s))
      "NaN" "+NaN")
    (clojure.test/are [expected s] (= expected (parse-double s))
      Double/PositiveInfinity "Infinity"
      Double/PositiveInfinity "+Infinity"
      Double/NegativeInfinity "-Infinity"))
  (testing "rejected"
    (clojure.test/are [s] (nil? (parse-double s))
      "" "." "1e" "+-5.6" "1dd" "NaNd"
      "nan" "infinity" "1,000" "\u00851.5" "١.٢"
      "0x1p0"))
  (testing "a non-string throws"
    (clojure.test/is (thrown? Exception (parse-double 42)))))

;;; parse-uuid (1.11)

(deftest test-parse-uuid
  (testing "the 36-char form, either case"
    (clojure.test/are [s] (= (System.Guid. "6ba7b810-9dad-11d1-80b4-00c04fd430c8") (parse-uuid s))
      "6ba7b810-9dad-11d1-80b4-00c04fd430c8"
      "6BA7B810-9DAD-11D1-80B4-00C04FD430C8"))
  (testing "rejected"
    (clojure.test/are [s] (nil? (parse-uuid s))
      "" "1-1-1-1-1"
      "6ba7b810-9dad-11d1-80b4-00c04fd430cg"
      "6ba7b8109dad11d180b400c04fd430c8"
      "{6ba7b810-9dad-11d1-80b4-00c04fd430c8}"
      " 6ba7b810-9dad-11d1-80b4-00c04fd430c8"
      "6ba7b810-9dad-11d1-80b4-00c04fd430c8\n"
      "6ba7b810-+dad-11d1-80b4-00c04fd430c8"
      "6ba7b810-0x9d-11d1-80b4-00c04fd430c8"))
  (testing "nil throws"
    (clojure.test/is (thrown? Exception (parse-uuid nil)))))
