(ns magic.test.dynamic
  (:require [clojure.test :refer [deftest is are]]
            [magic.api :as m]
            [magic.flags :as flags]))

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

(deftest dynamic-field-read-skips-same-named-method
  (are [expected form] (= expected (m/eval form))
    "field" '(do (definterface IReadFieldA (a []))
                 (deftype ReadFieldA [a]
                   IReadFieldA
                   (a [_] "method"))
                 (.-a (identity (ReadFieldA. "field"))))
    ;; a record's own meta()
    20 '(do (defrecord ReadFieldMeta [count meta])
            (.-meta (identity (->ReadFieldMeta 10 20))))))

(deftest dynamic-field-reads-property
  (is (= 3 (.-Length (identity "abc")))))

(deftest dynamic-field-read-without-field-or-property
  (are [message expr]
       (= [ArgumentException message]
          (try expr (catch Exception e [(type e) (.Message e)])))
    ;; only a method
    "Could not read field or property `GetHashCode` on target abc." (.-GetHashCode (identity "abc"))
    "Could not read field or property `Nope` on target abc." (.-Nope (identity "abc"))
    "Could not read field or property `Length` on target null." (.-Length (identity nil))))

(deftest zero-arity-method-call
  (are [expected form] (= expected (m/eval form))
    "ABC" '(. (identity "abc") (ToUpperInvariant))
    ;; a field of the same name
    "method" '(do (definterface ICallMethodA (a []))
                  (deftype CallMethodA [a]
                    ICallMethodA
                    (a [_] "method"))
                  (. (identity (CallMethodA. "field")) (a)))))

(deftest zero-arity-method-call-without-method
  (are [message expr]
       (= [ArgumentException message]
          (try expr (catch Exception e [(type e) (.Message e)])))
    ;; only a property, type unknown and known
    "Could not invoke zero arity method `Length` on target abc." (. (identity "abc") (Length))
    "Could not invoke zero arity method `Length` on target abc." (. "abc" (Length))
    ;; only a field, type unknown and known
    "Could not invoke zero arity method `KeyNumber` on target System.Security.Cryptography.CspParameters."
    (. (identity (System.Security.Cryptography.CspParameters.)) (KeyNumber))
    "Could not invoke zero arity method `KeyNumber` on target System.Security.Cryptography.CspParameters."
    (. (System.Security.Cryptography.CspParameters.) (KeyNumber))
    "Could not invoke zero arity method `Nope` on target abc." (. (identity "abc") (Nope))
    "Could not invoke zero arity method `Nope` on target null." (. (identity nil) (Nope))))

;; an instance target only has instance members, a static target static methods.
;; the set! rows write the value the member already has
(deftest dynamic-target-without-matching-kind-of-member
  (are [message expr]
       (= [ArgumentException message]
          (try expr (catch Exception e [(type e) (.Message e)])))
    ;; static method
    "Could not invoke zero arity member `NewGuid` on target 00000000-0000-0000-0000-000000000000."
    (.NewGuid (identity (Guid/Empty)))
    "Could not invoke zero arity method `NewGuid` on target 00000000-0000-0000-0000-000000000000."
    (. (identity (Guid/Empty)) (NewGuid))
    "Could not invoke instance member method `IsNullOrEmpty` on target abc (System.String) with argument types System.String."
    (.IsNullOrEmpty (identity "abc") "x")
    "Could not invoke instance member method `IsNullOrEmpty` on target abc (System.String) with argument types System.String."
    (.IsNullOrEmpty "abc" "x")
    ;; static property
    "Could not invoke zero arity member `InvariantCulture` on target en-US."
    (.InvariantCulture (identity (System.Globalization.CultureInfo. "en-US")))
    "Could not read field or property `InvariantCulture` on target en-US."
    (.-InvariantCulture (identity (System.Globalization.CultureInfo. "en-US")))
    "Could not set member `DefaultThreadCurrentCulture` on target en-US, no such member exists."
    (set! (.DefaultThreadCurrentCulture (identity (System.Globalization.CultureInfo. "en-US"))) nil)
    ;; static field
    "Could not invoke zero arity member `Empty` on target abc." (.Empty (identity "abc"))
    "Could not read field or property `Empty` on target abc." (.-Empty (identity "abc"))
    "Could not set member `Empty` on target 00000000-0000-0000-0000-000000000000, no such member exists."
    (set! (.Empty (identity (Guid/Empty))) (Guid/Empty))
    ;; the static Equals takes two arguments, the instance one takes one
    "Could not invoke static method `Equals` on type System.Object with argument types System.Int64."
    (Object/Equals 1)))

(deftest dynamic-instance-members
  (are [expected expr] (= expected expr)
    false (.CanTimeout (identity (System.IO.MemoryStream.)))
    false (.-CanTimeout (identity (System.IO.MemoryStream.)))
    false (.Equals (identity (ArgumentException. "m")) 1)
    ;; Exception's GetType hides Object's
    ArgumentException (.GetType (identity (ArgumentException. "m")))
    ArgumentException (. (identity (ArgumentException. "m")) (GetType))
    "src" (let [e (identity (ArgumentException. "m"))]
            (set! (.Source e) "src")
            (.Source e))
    ;; String also has a static Equals with two parameters
    true (.Equals (identity "a") "A" StringComparison/OrdinalIgnoreCase)))

(deftest dynamic-static-method-call
  (are [expected expr] (= expected expr)
    3 (Math/Abs (identity -3))
    3.5 (Math/Abs (identity -3.5))
    ;; inherited from Encoding
    "utf-8" (.WebName (System.Text.UTF8Encoding/GetEncoding (identity "utf-8")))))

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
