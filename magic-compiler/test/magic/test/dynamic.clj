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

;; the generated call sites take up to 19 arguments; a call with more goes through
;; Magic.Dispatch

(deftest method-invocation-with-many-arguments
  (are [n]
       (= (range n)
          (let [iface (gensym "IManyArgs")
                type (gensym "ManyArgs")
                params (repeatedly n #(gensym "p"))]
            (m/eval `(do (definterface ~iface (~'args [~@params]))
                         (deftype ~type []
                           ~iface
                           (~'args [~'_ ~@params] (list ~@params)))
                         (.args (identity (new ~type)) ~@(range n))))))
    19
    20
    21))

(deftest constructor-with-many-arguments
  (are [n]
       (= ["a" 7]
          (let [type (gensym "ManyFields")
                fields (repeatedly (- n 2) #(gensym "f"))]
            (m/eval `(do (deftype ~type [~(with-meta 's {:tag 'String})
                                         ~(with-meta 'i {:tag 'int})
                                         ~@fields])
                         ;; IComparable hides that "a" is a String, so the
                         ;; constructor is only found at run time
                         (let [x# (new ~type
                                       ~(with-meta `(identity "a") {:tag 'System.IComparable})
                                       (identity 7)
                                       ~@(repeat (- n 2) `(identity nil)))]
                           [(.-s x#) (.-i x#)])))))
    19
    20
    21))

(deftest constructor-with-wrong-argument-count
  (are [n]
       (= [ArgumentException
           (str "Could not invoke constructor `System.String` with types "
                (apply str (interpose ", " (repeat n "System.Int64"))) ".")]
          (try (m/eval `(new String ~@(repeat n `(identity 1))))
               (catch Exception e [(type e) (.Message e)])))
    19
    20
    21))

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
