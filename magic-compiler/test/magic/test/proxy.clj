(ns magic.test.proxy
  (:require [clojure.test :refer [deftest is are]]))

;; using identity to drop type information

(deftest direct-interop
  (are [expected expr] (= expected expr)
    9 (.count (proxy [clojure.lang.Counted] []
                (count [] (int 9))))
    9 (.Next (proxy [Random] [] (Next [] (int 9))))
    17 (let [p (proxy [Random clojure.lang.Counted] []
                 (count [] (int 8))
                 (Next [] (int 9)))]
         (+ (.count p) (.Next p)))))

(deftest base-class-arguments
  (are [expected expr] (= expected expr)
    (.Next (Random. 90)) (.Next (proxy [Random] [90]))
    (.Next (Random. 90)) (let [x 90]
                           (.Next (proxy [Random] [x])))))

(deftest nested-proxy
  (is (= 9
         (.Next (proxy [Random] []
                  (Next [] (.Next (proxy [Random] []
                                    (Next [] (int 9))))))))))

(deftest proxy-super-works
  (are [expected expr] (= expected expr)
    (let [r (Random. 90)] (int (* (.NextDouble r) (.Next r))))
    (let [x 90]
      (.Next
       (proxy [Random] [x]
         (Next [] (int (* (.NextDouble this) (proxy-super Next)))))))

    (let [r (Random. 0)] (int (+ (.NextDouble r) (.NextDouble r) (.NextDouble r))))
    (.Next
     (proxy [Random] [(int 0)]
       (Next [] (int (+ (proxy-super NextDouble) (proxy-super NextDouble) (proxy-super NextDouble))))))

    (let [r (Random. 0)] (.Next r) (.Next r) (.Next r) (.Next r))
    (.Next
     (proxy [Random] [(int 0)]
       (Next [] (proxy-super Next) (proxy-super Next) (proxy-super Next) (proxy-super Next))))

    (inc (.Next (Random. 0)))
    (.Next
     (proxy [Random] [(int 0)]
       (Next [] (int (+ 1 (try (proxy-super Next) (catch Exception e 0)))))))))

(deftest proxy-super-shadowed-this
  (are [expected expr] (= expected expr)
    (.Next (Random. 0))
    (.Next
     (proxy [Random] [(int 0)]
       (Next [] (let [^Random this this] (int (proxy-super Next))))))

    (let [r (Random. 90)] (int (* (.NextDouble r) (.Next r))))
    (let [x 90]
      (.Next
       (proxy [Random] [x]
         (Next [] (let [^Random this this]
                    (int (* (.NextDouble this) (proxy-super Next))))))))))