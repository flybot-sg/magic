(ns magic.test.literals
  (:require [clojure.test :refer [deftest is]]))

(deftest constants
  (is (= Int64 (type 2)))
  (is (= Double (type 2.0)))
  (is (= 2000000000.0 2e9))
  (is (= Double (type 2e9)))
  (is (= "hello" (str \h "ello")))
  (is (= :hello (keyword "hello"))))

(deftest tagged-literals
  (is (= 1192492800000 (inst-ms #inst "2007-10-16T00:00:00.000-00:00")))
  (is (= "3b8a31ed-fd89-4f1b-a00f-42e3d60cf5ce"
         (str #uuid "3b8a31ed-fd89-4f1b-a00f-42e3d60cf5ce")))
  (is (= [1577934245678 "00000000-0000-0000-0000-000000000001"]
         (let [[i u] [#inst "2020-01-02T03:04:05.678-00:00"
                      #uuid "00000000-0000-0000-0000-000000000001"]]
           [(inst-ms i) (str u)]))))

(deftest unsigned-constants
  (is (= UInt32 (type UInt32/MaxValue)))
  (clojure.test/is (= "4294967295" (str UInt32/MaxValue)))
  (is (= UInt64 (type UInt64/MaxValue)))
  (clojure.test/is (= "18446744073709551615" (str UInt64/MaxValue))))

(deftest sets
  (is (= (hash-set) #{})))

(deftest maps
  (is (= (hash-map) {})))

(deftest lists
  (is (= (vector) [])))