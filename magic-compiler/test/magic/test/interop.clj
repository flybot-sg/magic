(ns magic.test.interop
  (:require [clojure.test :refer [deftest is are]]
            [magic.api :as m]
            [magic.test.common :refer [compile-error-cause]]))

(deftest static-methods
  (are [expected expr] (= expected expr)
    90 (Math/Abs 90)
    1 (Math/Abs (Math/Sign 78))))

(deftest static-fields
  (is (= 3.141592653589793 Math/PI))
  (is (= 0 (.Length Type/EmptyTypes))))

(deftest static-properties
  (is (= "us-ascii" (.WebName System.Text.Encoding/ASCII))))

(deftest zero-arity-instance-member
  (are [expected expr] (= expected expr)
    5 (.Length "hello")
    String (.GetType "hello")
    Int64 (.GetType 90)
    Double (.GetType 90.0)))

(deftest instance-method
  (are [expected expr] (= expected expr)
    "llo " (.Substring "hello world" 2 4)
    "llo " (.Substring "hello world" (int 2) (int 4))))

(deftest instance-fields
  (let [xx (System.Security.Cryptography.CspParameters.)]
    (is (nil? (.KeyContainerName xx)))
    (is (= -1 (.KeyNumber xx)))))

(deftest instance-field-set
  (let [xx (System.Security.Cryptography.CspParameters.)]
    (set! (.KeyContainerName xx) "Hello!")
    (is (= "Hello!" (.KeyContainerName xx)))))

(deftest constructor
  (are [expected expr] (= expected (str expr))
    "1.2.3" (Version. 1 2 3)
    "1.2.3" (Version. (int 1) (int 2) (int 3))
    "0.0" (Version.)
    "ca761232-ed42-11ce-bacd-00aa0057b223" (Guid. "ca761232ed4211cebacd00aa0057b223")))

(deftest init-object
  (is (= "00000000-0000-0000-0000-000000000000" (str (Guid.)))))

(deftest unresolvable-type-hint-spaced-pipe
  (is
   (re-find #"Unable to resolve type hint"
            (compile-error-cause '(System.Guid. ^|System.Byte [] | (byte-array 16))))))

(deftest unresolvable-type-hint-bare-symbol
  (is
   (re-find #"Unable to resolve type hint"
            (compile-error-cause '(System.Guid. ^NoSuchType (byte-array 16))))))

(deftest resolvable-array-type-hint-still-works
  (is (= "00000000-0000-0000-0000-000000000000"
         (str (System.Guid. ^|System.Byte[]| (byte-array 16))))))

(deftest inherited-interface-property
  (is
   (= 2 (m/eval '(let [d (System.Collections.Hashtable.)]
                   (.Add d "a" 1)
                   (.Add d "b" 2)
                   (.Count ^System.Collections.IDictionary d)))))
  (is
   (= 2 (m/eval '(let [d (System.Collections.Hashtable.)]
                   (.Add d "a" 1)
                   (.Add d "b" 2)
                   (.-Count ^System.Collections.IDictionary d))))))

(deftest inherited-class-property-still-resolves
  (is
   (= "boom" (m/eval '(.Message ^System.ArgumentException
                                (System.ArgumentException. "boom"))))))

(deftest by-ref-local
  (is
   (= [true 42] (m/eval '(let [r (long 0)]
                           [(Int64/TryParse "42" (by-ref r)) r])))))

(deftest by-ref-type-hinted-local
  (is
   (= [true 42] (m/eval '(let [r (long 0)]
                           [(Int64/TryParse "42" (by-ref ^long r)) r])))))

(deftest generic-type-over-another-assemblys-array-resolves
  (is (= 0 (m/eval '(.Count (|System.Collections.Generic.List`1[clojure.lang.Keyword[]]|.))))))

(defn- set!-errors
  "The compile errors of form with its value used and unused. A fn body, since
   a top-level do compiles each form with its value used."
  [form]
  (mapv compile-error-cause [form (list 'fn [] form nil)]))

(deftest set!-invalid-target
  (are [message form] (= [message message] (set!-errors form))
    ;; a zero-arg method
    "Invalid assignment target" '(set! (.GetHashCode "x") 1)
    "Invalid assignment target" '(set! (. "x" (GetHashCode)) 1)
    "Invalid assignment target" '(set! (. System.Guid NewGuid) 1)
    ;; a member the analyzer couldn't find
    "Could not find instance method, field, or property Nope for type System.String while analyzing form (.Nope \"x\")"
    '(set! (.Nope "x") 1)
    "Could not find instance field, or property Nope for type System.String while analyzing form (.-Nope \"x\")"
    '(set! (.-Nope "x") 1)
    "Could not find static method, field, or property Nope for type System.Guid while analyzing form (. System.Guid Nope)"
    '(set! (. System.Guid Nope) 1)
    ;; a local that isn't a deftype's mutable field
    "Cannot assign to non-mutable: x" '(let [x 1] (set! x 2))
    ;; anything else
    "Invalid assignment target" '(set! (identity 1) 2)
    "Invalid assignment target" '(set! (.Substring (identity "x") 1) 2)))

(deftest set!-hinted-target
  (are [expected form] (= expected (m/eval form))
    ;; an untyped and a typed member
    "a" '(let [x (identity (System.Security.Cryptography.CspParameters.))]
           (set! ^String (.-KeyContainerName x) "a")
           (.KeyContainerName x))
    "a" '(let [x (System.Security.Cryptography.CspParameters.)]
           (set! ^String (.-KeyContainerName x) "a")
           (.KeyContainerName x))
    ;; a var
    5 '(binding [*print-length* 1]
         (set! ^long *print-length* 5)
         *print-length*)))
