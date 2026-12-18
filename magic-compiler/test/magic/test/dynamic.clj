(ns magic.test.dynamic
  (:require [clojure.test :refer [deftest is are]]))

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

(deftest field-set
  (is
   (= "Hello!"
      (let [xx (identity (System.Security.Cryptography.CspParameters.))]
        (set! (.KeyContainerName xx) "Hello!")
        (.KeyContainerName xx))))
  ;; works in MAGIC because we convert more consistently
  ;; fails in ClojureCLR because Int64 cannot be converted to Int32
  ;; in this context
  #_
    (let [xx (identity (System.Security.Cryptography.CspParameters.))]
      (set! (.KeyNumber xx) 99)
      (.KeyNumber xx)))