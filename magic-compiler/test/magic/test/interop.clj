(ns magic.test.interop
  (:require [clojure.test :refer [deftest]]
            [magic.api :as m])
  (:use magic.test.common))

(deftest static-methods
  (cljclr=magic
   (Math/Abs 90)
   (Math/Abs (Math/Sign 78))))

(deftest static-fields
  (cljclr=magic
   Math/PI
   Type/EmptyTypes))

(deftest static-properties
  (cljclr=magic
   System.Text.Encoding/ASCII))

(deftest zero-arity-instance-member
  (cljclr=magic
   (.Length "hello")
   (.GetType "hello")
   (.GetType 90)
   (.GetType 90.0)))

(deftest instance-method
  (cljclr=magic
   (.Substring "hello world" 2 4)
   (.Substring "hello world" (int 2) (int 4))))

(deftest instance-fields
  (let [xx (System.Security.Cryptography.CspParameters.)]
    (.KeyContainerName xx))
  (let [xx (System.Security.Cryptography.CspParameters.)]
    (.KeyNumber xx)))

(deftest constructor
  (cljclr=magic
   (Version. 1 2 3)
   (Version. (int 1) (int 2) (int 3))
   (Version.)
   (Guid. "ca761232ed4211cebacd00aa0057b223")))

(deftest init-object
  (cljclr=magic
   (Guid.)))

(deftest unresolvable-type-hint-spaced-pipe
  (clojure.test/is
   (re-find #"Unable to resolve type hint"
            (compile-error-cause '(System.Guid. ^|System.Byte [] | (byte-array 16))))))

(deftest unresolvable-type-hint-bare-symbol
  (clojure.test/is
   (re-find #"Unable to resolve type hint"
            (compile-error-cause '(System.Guid. ^NoSuchType (byte-array 16))))))

(deftest resolvable-array-type-hint-still-works
  (cljclr=magic
   (System.Guid. ^|System.Byte[]| (byte-array 16))))

(deftest inherited-interface-property
  (clojure.test/is
   (= 2 (m/eval '(let [d (System.Collections.Hashtable.)]
                   (.Add d "a" 1)
                   (.Add d "b" 2)
                   (.Count ^System.Collections.IDictionary d)))))
  (clojure.test/is
   (= 2 (m/eval '(let [d (System.Collections.Hashtable.)]
                   (.Add d "a" 1)
                   (.Add d "b" 2)
                   (.-Count ^System.Collections.IDictionary d))))))

(deftest inherited-class-property-still-resolves
  (clojure.test/is
   (= "boom" (m/eval '(.Message ^System.ArgumentException
                                (System.ArgumentException. "boom"))))))

(deftest by-ref-local
  (clojure.test/is
   (= [true 42] (m/eval '(let [r (long 0)]
                           [(Int64/TryParse "42" (by-ref r)) r])))))

(deftest by-ref-type-hinted-local
  (clojure.test/is
   (= [true 42] (m/eval '(let [r (long 0)]
                           [(Int64/TryParse "42" (by-ref ^long r)) r])))))

(deftest generic-type-over-another-assemblys-array-resolves
  (clojure.test/is (= 0 (m/eval '(.Count (|System.Collections.Generic.List`1[clojure.lang.Keyword[]]|.))))))
