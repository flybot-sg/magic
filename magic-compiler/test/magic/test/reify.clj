(ns magic.test.reify
  (:require [clojure.test :refer [deftest is are testing]]
            [magic.test.common :refer [compile-error-cause]]))

(deftest direct-interop
  (are [expected expr] (= expected expr)
    9 (.count (reify clojure.lang.Counted
                (count [_] (int 9))))
    15 (let [p (reify clojure.lang.Counted
                 (count [_] (int 8))
                 (GetHashCode [_] 7))]
         (+ (.count p) (.GetHashCode p)))
    16 (let [p (reify clojure.lang.Counted
                 (count [_] (int 8))
                 (GetHashCode [self] (.count self)))]
         (+ (.count p) (.GetHashCode p)))))

(deftest closures
  (are [expected expr] (= expected expr)
    90 (let [x 90]
         (.count (reify clojure.lang.Counted
                   (count [_] (int x)))))
    90 (let [f (fn [x] (reify clojure.lang.Counted
                         (count [_] (int x))))
             r (f 90)]
         (.count r))))

(deftest nested-proxy
  (are [expected expr] (= expected expr)
    999 (.count (reify clojure.lang.Counted
                  (count [self]
                    (.count (reify clojure.lang.Counted
                              (count [self] (.count (reify clojure.lang.Counted
                                                      (count [self] 999)))))))))
    1077 (let [x 78]
           (.count (reify clojure.lang.Counted
                     (count [self]
                       (.count (reify clojure.lang.Counted
                                 (count [self] (.count (reify clojure.lang.Counted
                                                         (count [self] (+ x 999)))))))))))
    1089 (let [x 78
               y 12]
           (.count (reify clojure.lang.Counted
                     (count [self]
                       (.count (reify clojure.lang.Counted
                                 (count [self] (+ y (.count (reify clojure.lang.Counted
                                                              (count [self] (+ x 999))))))))))))))

(deftest metadata
  (are [expected expr] (= expected expr)
    nil (meta (reify clojure.lang.Counted
                (count [_] 9)))
    [{:foo :bar} {:baz :qux}] (let [r ^{:foo :bar}
                                    (reify clojure.lang.Counted
                                      (count [_] 9))]
                                [(meta r) (meta (with-meta r {:baz :qux}))]))
  (testing "CLJ-2945 Reify form and obj meta"
    (are [m x] (= (set (keys m)) x)
      (meta (reify clojure.lang.ILookup)) #{}
      (meta ^:foo (reify clojure.lang.ILookup)) #{:foo}
      (meta (macroexpand-1 '(reify clojure.lang.ILookup))) #{:line :column :source-span}
      (meta (macroexpand-1 '^:foo (reify clojure.lang.ILookup))) #{:line :column :foo :source-span})))

(deftest fallbacks
  (is (= 8
         (let [r (reify clojure.lang.Counted)]
           (try
             (.count r)
             ;; we throw a different exception type than ClojureCLR
             (catch Exception e
               8))))))

(deftest explicit-implementations
  (is
   (= [[:iseq :a] [:ipc :b]]
      (let [v (volatile! [])
            r (reify clojure.lang.ISeq
                (clojure.lang.ISeq.cons
                  [self x] (vswap! v conj [:iseq x]) self)
                (clojure.lang.IPersistentCollection.cons
                  [self x] (vswap! v conj [:ipc x]) self))
            ^clojure.lang.ISeq iseq r
            ^clojure.lang.IPersistentCollection ipc r]
        (.cons iseq :a)
        (.cons ipc :b)
        @v))))

(deftest object-as-parent
  (are [expected expr] (= expected expr)
    7 (.GetHashCode (reify System.Object (GetHashCode [_] 7)))
    [true false 7] (let [o (reify System.Object
                             (Equals [_ x] (= x :sentinel))
                             (GetHashCode [_] 7))]
                     [(.Equals o :sentinel) (.Equals o :other) (.GetHashCode o)])
    [1 42] (let [o (reify clojure.lang.Counted System.Object
                     (count [_] 1)
                     (GetHashCode [_] 42))]
             [(.count o) (.GetHashCode o)])))

(deftest rejects-non-object-class
  (is
   (= "reify only supports interfaces or System.Object as parent types, got System.IO.MemoryStream"
      (compile-error-cause '(reify System.IO.MemoryStream (ToString [_] "x"))))))
