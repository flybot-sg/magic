(ns magic.test.dynamic
  (:require [clojure.test :refer [deftest is are]]
            [magic.api :as m]
            [magic.flags :as flags]
            [magic.test.common :refer [compile-error-cause]]))

;; using identity to drop type information

(deftest zero-arity-invocations
  (are [expected expr] (= expected expr)
    5 (.Length (identity "hello"))
    String (.GetType (identity "hello"))
    Int64 (.GetType (identity 90))
    Double (.GetType (identity 90.0))))

(deftest method-invocation
  (are [expected expr] (= expected expr)
    "llo" (.Substring (identity "hello") 2 3)
    "llo" (.Substring (identity "hello") 2.5 3.2)
    "llo" (.Substring (identity "hello") (int 2) (int 3))))

;; mapv reuses one call site, with repeated and new argument types
(deftest static-and-constructor-invocation
  (are [expected form] (= expected (m/eval form))
    [2 2.5 3] '(mapv (fn [x] (Math/Max x (identity 2))) [1 2.5 3])
    ["a" "" "b"] '(mapv (fn [x] (str (new System.Text.StringBuilder x))) ["a" 16 "b"])))

(defn- error-of [form]
  (try (m/eval form)
       (catch Exception e [(type e) (.Message e)])))

(deftest method-without-a-match
  (are [message form]
       (= (repeat 2 [ArgumentException message])
          (for [legacy? [false true]]
            (binding [flags/*legacy-dynamic-callsites* legacy?] (error-of form))))
    "Could not invoke instance member method `nope` on target 5 (System.Int64) with argument types System.Int64, null, System.String."
    '(.nope (identity 5) 1 nil "a")
    "Could not invoke static method `Max` on type System.Math with argument types System.Int64, null, System.String."
    '(Math/Max (identity 1) (identity nil) (identity "a"))
    ;; a lone nil must not become the params array itself
    "Could not invoke static method `Max` on type System.Math with argument types null."
    '(Math/Max (identity nil))))

(deftest constructor-without-a-match
  (is (= [ArgumentException "Could not invoke constructor `System.Version` with types System.Int64, null, System.String, System.Int64, System.Int64."]
         (error-of '(new Version (identity 1) (identity nil) (identity "a") 1 1)))))

(deftest static-method-without-arguments-or-a-match
  (is (= "Could not find static method nope with args [] for type System.Math while analyzing form (. Math (nope))"
         (compile-error-cause '(. Math (nope))))))

(deftest field-read
  (are [expected expr] (= expected expr)
    nil (let [xx (identity (System.Security.Cryptography.CspParameters.))]
          (.KeyContainerName xx))
    -1 (let [xx (identity (System.Security.Cryptography.CspParameters.))]
         (.KeyNumber xx))
    nil (let [xx (identity (System.Security.Cryptography.CspParameters.))]
          (.-KeyContainerName xx))
    -1 (let [xx (identity (System.Security.Cryptography.CspParameters.))]
         (.-KeyNumber xx))))

(deftest field-set
  (is
   (= "Hello!"
      (let [xx (identity (System.Security.Cryptography.CspParameters.))]
        (set! (.KeyContainerName xx) "Hello!")
        (.KeyContainerName xx))))
  ;; the long 99 is converted to KeyNumber's Int32
  (is
   (= 99
      (let [xx (identity (System.Security.Cryptography.CspParameters.))]
        (set! (.KeyNumber xx) 99)
        (.KeyNumber xx)))))

(deftest dynamic-field-set
  (is (= ["used" "used" "unused"]
         (let [xx (identity (System.Security.Cryptography.CspParameters.))
               used (set! (.-KeyContainerName xx) "used")
               after-used (.KeyContainerName xx)]
           (set! (.-KeyContainerName xx) "unused")
           [used after-used (.KeyContainerName xx)]))))

;; an untyped set! never resolves to a method, even one named like the field
(deftest dynamic-set-skips-same-named-method
  (is
   (= [9 9 10]
      (m/eval '(do (definterface ISetFieldA (a []))
                   (deftype SetFieldA [^:unsynchronized-mutable a]
                     ISetFieldA
                     (a [_] :method))
                   (let [x (identity (SetFieldA. 1))
                         used (set! (.a x) 9)
                         after-used (.-a ^SetFieldA x)]
                     (set! (.a x) 10)
                     [used after-used (.-a ^SetFieldA x)]))))))

(deftest dynamic-set-converts-to-member-type
  (are [legacy?]
       (= [1.2 1 9]
          (binding [flags/*legacy-dynamic-callsites* legacy?]
            (m/eval '(let [xx (identity (System.Security.Cryptography.CspParameters.))
                           used (set! (.KeyNumber xx) 1.2)
                           after-used (.KeyNumber xx)]
                       (set! (.KeyNumber xx) 9)
                       [used after-used (.KeyNumber xx)]))))
    false
    true))
