(ns magic.test.letfn
  (:require [clojure.test :refer [deftest is]]
            [magic.api :as magic]))

(deftest invocation
  (is (= [30 90]
         (letfn [(twice [x]
                   (* x 2))
                 (six-times [y]
                   (* (twice y) 3))]
           [(twice 15) (six-times 15)]))))

(deftest mutual-recursion
  (is (= [false true]
         (letfn [(even2 [n] (neven? n))
                 (neven? [n] (if (zero? n) true (nodd? (dec n))))
                 (nodd? [n] (if (zero? n) false (neven? (dec n))))]
           [(even2 91) (even2 90)]))))
