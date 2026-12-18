(ns magic.test.special
  (:require [clojure.test :refer [deftest is are]]))

(deftest if-expr
  (are [expected expr] (= expected expr)
    2 (if true 2 3)
    3 (if false 2 3)
    2 (if 1 2 3)
    2 (if "hello" 2 3)
    1 (if true 1)
    nil (if false 1)
    nil (if (< 10 1) 2 (clojure.lang.RT/load "run"))))

(deftest let-expr
  (are [expected expr] (= expected expr)
    1 (let [a 1] a)
    3 (let [a 1 b 2] (+ a b))
    3 (let [c 90 a 1 b 2] (+ a b))
    182 (let [a 90 a (+ a 1) b (* a 2)] (+ a a))
    6 (let [a 1 b 2] (let [c (+ a b)] (* a b c)))))

(deftest if+let-expr
  (are [expected expr] (= expected expr)
    3 (let [a true] (if a 3 4))
    4 (let [a false] (if a 3 4))
    4 (if true (let [a false] (if a 3 4)))
    nil (if false (let [a false] (if a 3 4)))
    4 (if 1 (let [a false] (if a 3 4)))
    4 (if "hello" (let [a false] (if a 3 4)))))

(deftest loop-expr
  (are [expected expr] (= expected expr)
    0 (loop [a 0] a)
    100 (loop [a 100]
          (if (> 0 a)
            (recur (dec a))
            a))
    100 (loop [a 100]
          (if (> 0 a)
            (recur (dec a))
            (loop [a 100]
              (if (> 0 a)
                (recur (dec a))
                (loop [a 100]
                  (if (> 0 a)
                    (recur (dec a))
                    a))))))))

(deftest do-expr
  (are [expected expr] (= expected expr)
    nil (do)
    3 (do 1 2 3)
    109 (let [sb (System.Text.StringBuilder.)]
          (+
           (do 1 (.Append sb "hello") 2 (.Append sb "world") 99)
           (.Length (.ToString sb))))))


(deftest try-catch-throw
  (are [expected expr] (= expected expr)
    1 (try 1)
    90 (try 90 (catch Exception e 89))
    89 (try (throw (Exception. "oops")) 90 (catch Exception e 89))
    1 (try 1 (catch Exception e (clojure.lang.RT/load "hello")))
    1 (try 1 (catch Exception e (throw e)))
    Int64 (type (try 1 (catch Exception e (throw e))))
    2 (+ 1 (try 1 (catch Exception e 2)))
    4 (+ 1 (do 2 (try 1 (catch Exception e 2)) 3))
    4 (+ 1 (do 2 (try (throw (Exception. "oops")) (catch Exception e 2)) 3))
    "boom" (try
             (try (throw (Exception. "boom"))
                  (catch Exception e (let [pn (.Message e)] (throw (Exception. pn)))))
             (catch Exception e2 (.Message e2)))))

(deftest set!-expr
  (is (= "Hel"
         (let [sb (System.Text.StringBuilder. "Hello World")]
           (set! (.Length sb) 3)
           (.ToString sb)))))

(deftest invoke-expr
  (are [expected expr] (= expected expr)
    91 (inc 90)
    93 (inc (inc (inc 90)))
    '(1 2 3 4 5 6 7 8 9 10) (map inc (range 10))))

(deftest var-expr
  (is (identical? str @#'clojure.core/str))
  (is (identical? + @#'clojure.core/+)))

(deftest the-var-expr
  (is (identical? (find-var 'clojure.core/str) (var clojure.core/str)))
  (is (identical? (find-var 'clojure.core/+) (var clojure.core/+))))

(deftest fn-expr
  (are [expected expr] (= expected expr)
    160 (let [f (fn [x] (* x 2))]
          (f 80))
    1117 (let [f (fn
                   ([x] (* x 2))
                   ([x y] (* x y)))]
           (+ (f 80) (f 87 11)))
    93 (let [x 1
             y 2
             f (fn [z] (+ x y z))]
         (f 90))
    93 (let [x 1
             y 2
             f (fn [] (fn [z] (+ x y z)))
             g (f)]
         (g 90))))

;; this just tests that the monitor forms compile
;;it does not test their semantics!
(deftest monitors
  (is (= 90
         (let [lock (Object.)]
           (try
             (monitor-enter lock)
             90
             (finally
               (monitor-exit lock)))))))

(deftest try-catch-finally-throw-exprs
  (are [expected expr] (= expected expr)
    1 (try 1)
    1 (try 1 (catch Exception e 2))
    1 (try 1 (catch Exception e 2) (finally 3))
    45 (try
         (nth Type/EmptyTypes 7)
         (catch IndexOutOfRangeException e 45)
         (finally 99))
    45 (try
         (nth Type/EmptyTypes 7)
         (catch IndexOutOfRangeException e 45)
         (catch IndexOutOfRangeException e 46)
         (catch IndexOutOfRangeException e 47))
    45 (try
         (nth Type/EmptyTypes 7)
         (catch IndexOutOfRangeException e 45)
         (catch IndexOutOfRangeException e 46)
         (catch IndexOutOfRangeException e 47)
         (finally 99))
    10 (try
         (nth Type/EmptyTypes 7)
         (catch Exception e 10)
         (catch IndexOutOfRangeException e 45))
    10 (try
         (nth Type/EmptyTypes 7)
         (catch Exception e 10)
         (catch IndexOutOfRangeException e 45)
         (finally 99))
    10 (try
         (nth Type/EmptyTypes 7)
         (catch Exception e 10)
         (catch IndexOutOfRangeException e 45))
    10 (try
         (nth Type/EmptyTypes 7)
         (catch Exception e 10)
         (catch IndexOutOfRangeException e 45)
         (finally 99))
    10 (try
         (nth Type/EmptyTypes 7)
         (catch Exception e 10)
         (catch Exception e 11)
         (catch Exception e 12)
         (catch Exception e 13)
         (catch IndexOutOfRangeException e 45))
    10 (try
         (nth Type/EmptyTypes 7)
         (catch Exception e 10)
         (catch Exception e 11)
         (catch Exception e 12)
         (catch Exception e 13)
         (catch IndexOutOfRangeException e 45)
         (finally 99))
    45 (try
         (nth Type/EmptyTypes 7)
         (catch IndexOutOfRangeException e 45)
         (catch Exception e 10))
    45 (try
         (nth Type/EmptyTypes 7)
         (catch IndexOutOfRangeException e 45)
         (catch Exception e 10)
         (finally 99))
    10 (try
         (throw (Exception.))
         (catch IndexOutOfRangeException e 45)
         (catch Exception e 10))
    10 (try
         (throw (Exception.))
         (catch Exception e 10)
         (catch IndexOutOfRangeException e 45))
    10 (try
         (try
           (try
             (throw (Exception.))
             (catch IndexOutOfRangeException e 45))
           (catch IndexOutOfRangeException e 45))
         (catch Exception e 10)
         (catch IndexOutOfRangeException e 45))))

(deftest quote-exprs
  (are [expected expr] (= expected expr)
    (list '+ 1 2 4 5) (quote (+ 1 2 4 5))
    (list '+ 1 "2" 4 "5") (quote (+ 1 "2" 4 "5"))
    (list '+ 'a 'b 'c 'd) (quote (+ a b c d))
    (vector 1 2 3 4) (quote [1 2 3 4])
    (vector "1" 2 "3" 4) (quote ["1" 2 "3" 4])
    (vector 'a 'b 'c 'd) (quote [a b c d])
    (hash-map :foo 1 :bar 2) (quote {:foo 1 :bar 2})
    (hash-map :foo 'a :bar 2) (quote {:foo a :bar 2})
    (hash-map 'a 'b 'c 'd) (quote {a b c d})
    (hash-set 1 2 3 4) (quote #{1 2 3 4})
    (hash-set "1" 2 "3" 4) (quote #{"1" 2 "3" 4})
    (hash-set 'a 'b 'c 'd) (quote #{a b c d}))
  ;; = treats a list and a vector with the same elements as equal
  (is (list? (quote (+ 1 2 4 5))))
  (is (vector? (quote [1 2 3 4]))))

(deftest with-meta-exprs
  (are [expected expr] (= expected expr)
    [1 2 3 4] (let [xx (* 9 Math/PI) jj ^{:meta "data" :expr xx} [1 2 3 4]]
                jj)
    {:meta "data" :expr (* 9 Math/PI)} (let [xx (* 9 Math/PI) jj ^{:meta "data" :expr xx} [1 2 3 4]]
                                         (meta jj))
    [1 2 3 4] (let [jj ^{:meta "data"} [1 2 3 4]] jj)
    {:meta "data"} (let [jj ^{:meta "data"} [1 2 3 4]] (meta jj))
    {:foo 12} (let [jj ^{:meta "data"} {:foo 12}] jj)
    {:meta "data"} (let [jj ^{:meta "data"} {:foo 12}] (meta jj))))
