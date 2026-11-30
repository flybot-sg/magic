(ns refresh
  "Recompile committed .clj.dll files from their source and redeploy them to
   nostrand/references/ and nostrand/bin/Release/net471/. Run after editing a
   source file below.

   refresh/stdlib    clojure.*.clj.dll from magic-compiler/src/stdlib/**/*.clj,
                     also deployed to magic-unity/Runtime/magic/
   refresh/nostrand  nostrand.*.clj.dll from nostrand/nostrand/**/*.clj and
                     magic.deps.*.clj.dll from magic-deps/magic/deps/*.clj, the
                     magic.deps ones also deployed to magic-unity/Editor/Compiler/

   Why this exists: clojure.core/load-one picks between .clj source and .clj.dll
   by mtime comparison. git checkout sets arbitrary mtimes. If the DLL on disk
   does not contain a source fix, the runtime may silently use the stale DLL
   and the fix has no effect. These tasks keep both in lockstep.
   Compilation is deterministic, so `bb check-drift` byte-diffs the redeployed
   DLLs against HEAD: a stale DLL shows up as a byte difference, whatever
   caused it (the source, the compiler, or the C# runtime)."
  (:require [magic.api :as api]
            [clojure.string :as str])
  (:import [System.IO File Path Directory FileInfo StreamReader]))

(def ^:private refs "../nostrand/references")
(def ^:private bin "../nostrand/bin/Release/net471")
(def ^:private unity "../magic-unity/Runtime/magic")
(def ^:private unity-compiler "../magic-unity/Editor/Compiler")
(def ^:private stdlib-root "src/stdlib")
(def ^:private magic-deps-root "../magic-deps")
(def ^:private nostrand-roots [magic-deps-root "../nostrand"])

(def ^:private bootstrap-namespaces
  "Namespaces this task must not recompile: clojure.core plus the eight units
   build.clj compiles with it. Recompiling core.clj re-executes its top-level
   forms here, rebinding *load-paths* so nothing compiled afterwards resolves
   its source. The six `(in-ns 'clojure.core)` sub-files and the two namespaces
   core.clj pulls in are that same unit, and recompiling one of them re-emits
   clojure.core, which this task cannot write."
  '#{clojure.core
     clojure.core-clr
     clojure.core-proxy
     clojure.core-print
     clojure.core-deftype
     clojure.clr.io
     clojure.gvec
     clojure.genclass
     clojure.core.protocols})

(defn- top-level-ns?
  "True if the file's first non-comment, non-blank line starts with `(ns`.
   Sub-files included via `(load ...)` from a parent start with `(in-ns ...)`
   and compile standalone only after their parent has loaded (compiling the
   parent interns every var the sub-file's forms reference)."
  [^FileInfo src-file]
  (with-open [r (StreamReader. (.FullName src-file))]
    (loop []
      (let [line (.ReadLine r)]
        (cond
          (nil? line)                       false
          (re-find #"^\s*(?:;.*)?$" line)   (recur)
          (re-find #"^\s*\(ns(\s|$)" line)  true
          :else                             false)))))

(defn- dll->ns-symbol
  "clojure.pprint.pretty_writer.clj.dll -> clojure.pprint.pretty-writer (symbol)."
  [^String dll-filename]
  (-> dll-filename
      (str/replace #"\.clj\.dll$" "")
      (str/replace \_ \-)
      symbol))

(defn- ns-symbol->source-file
  "ns-sym's .clj under root, e.g. clojure.pprint.pretty-writer under src/stdlib
   -> src/stdlib/clojure/pprint/pretty_writer.clj (FileInfo, or nil if absent)."
  [root ns-sym]
  (let [rel (-> (str ns-sym)
                (str/replace \- \_)
                (str/replace \. (System.IO.Path/DirectorySeparatorChar)))
        p   (Path/Combine root (str rel ".clj"))]
    (when (File/Exists p) (FileInfo. p))))

(defn- compile-namespaces!
  "Compile each namespace into tmp-dir, printing progress. Returns a vector of
   [ns message] for the ones that threw, empty when all of them compiled."
  [namespaces tmp-dir]
  (binding [clojure.core/*warn-on-reflection* true
            clojure.core/*compile-path*       tmp-dir
            clojure.core/*compile-files*      true]
    (reduce (fn [failed ns]
              (print (str "compiling " ns " ... "))
              (flush)
              (try
                ;; the ns form re-runs here; let it retarget an alias or a non-core refer
                (when-let [n (find-ns ns)]
                  (doseq [a (keys (ns-aliases n))] (ns-unalias n a))
                  (doseq [[sym ^clojure.lang.Var v] (ns-refers n)
                          :when (not= (the-ns 'clojure.core) (.Namespace v))]
                    (ns-unmap n sym)))
                (api/compile-namespace ns {:suppress-print-forms true})
                (println "ok")
                failed
                (catch Exception e
                  (let [message (str (.Message e) (some->> e .InnerException .Message (str ": ")))]
                    (println "FAILED:" message)
                    (conj failed [ns message])))))
            []
            namespaces)))

(defn- compile-and-deploy!
  "Deploys only if every namespace compiles. Deploys the DLLs matching globs;
   dests maps each destination directory to a predicate on the file name."
  [task namespaces tmp-dir globs dests]
  (when (Directory/Exists tmp-dir) (Directory/Delete tmp-dir true))
  (Directory/CreateDirectory tmp-dir)

  (when-let [failures (seq (compile-namespaces! namespaces tmp-dir))]
    (println (str (count failures) " of " (count namespaces)
                  " namespaces failed to compile, so nothing was deployed"
                  " and the committed DLLs are untouched:"))
    (doseq [[ns message] failures]
      (println (str "  " ns " - " message)))
    (throw (ex-info (str "refresh/" task " did not compile every namespace")
                    {:failed (mapv first failures)})))

  (let [produced (->> globs
                      (mapcat #(Directory/EnumerateFiles tmp-dir %))
                      (map #(Path/GetFileName ^String %))
                      sort
                      vec)]
    (println (str "compiled " (count produced) " DLLs to " tmp-dir))
    (doseq [f produced
            :let [src (Path/Combine tmp-dir f)]
            [dest accept?] dests
            :when (accept? f)]
      (File/Copy src (Path/Combine dest f) true))
    (Directory/Delete tmp-dir true))
  (println "done."))

(defn stdlib [& _args]
  ;; ordinal sort: compile order feeds the gensym stream, and the default
  ;; culture-sensitive string compare orders differently across OS collations
  (let [dll-files     (->> (Directory/EnumerateFiles refs "clojure.*.clj.dll")
                           (map #(Path/GetFileName ^String %))
                           (sort (fn [^String a ^String b] (String/CompareOrdinal a b)))
                           vec)
        all-nss       (mapv dll->ns-symbol dll-files)
        ns->src       (into {} (for [ns all-nss
                                     :let [f (ns-symbol->source-file stdlib-root ns)]
                                     :when f]
                                 [ns f]))
        bootstrap-nss (filter bootstrap-namespaces all-nss)
        missing-src   (->> all-nss
                           (remove bootstrap-namespaces)
                           (remove ns->src))
        sourced-nss   (->> all-nss
                           (remove bootstrap-namespaces)
                           (filter ns->src))
        top-level-nss (vec (filter #(top-level-ns? (ns->src %)) sourced-nss))
        ;; (in-ns ...) sub-files, compiled after every top-level ns so their
        ;; parent's compile has interned the vars they reference. The mtime
        ;; rules keep the parent's own (load ...) from re-emitting them, so
        ;; without this explicit pass they would never be recompiled.
        subfile-nss   (vec (remove (set top-level-nss) sourced-nss))]
    (println (str "found " (count all-nss) " deployed stdlib DLLs, "
                  (count top-level-nss) " top-level, "
                  (count subfile-nss) " sub-files, "
                  (count bootstrap-nss) " bootstrap-owned (bb bootstrap), "
                  (count missing-src) " without source (skipped)"))
    (when (seq missing-src)
      (doseq [ns missing-src] (println "  missing source for" ns)))

    (compile-and-deploy! "stdlib"
                         (concat top-level-nss subfile-nss)
                         (Path/GetFullPath "target/refresh-stdlib")
                         ["clojure.*.clj.dll"]
                         {refs any? bin any? unity any?})))

(def ^:private nostrand-namespaces
  ;; compile a namespace only after the namespaces it requires
  '[nostrand.deps.nuget
    magic.deps.git
    magic.deps.submodules
    magic.deps.basis
    magic.deps.magic-edn
    magic.deps.load-path
    nostrand.core
    nostrand.repl
    nostrand.cli
    nostrand.tasks
    nostrand.exec
    nostrand.main])

(defn- magic-deps-dll?
  "Whether dll's source is under magic-deps. nostrand/'s namespaces are the
   nos command line's and stay out of the Editor."
  [dll]
  (some? (ns-symbol->source-file magic-deps-root (dll->ns-symbol dll))))

(defn nostrand [& _args]
  (println (str "compiling " (count nostrand-namespaces) " nostrand namespaces"))
  ;; nostrand's sources are outside magic-compiler's :paths
  (binding [clojure.core/*load-paths* (into (vec clojure.core/*load-paths*) nostrand-roots)]
    (compile-and-deploy! "nostrand"
                         nostrand-namespaces
                         (Path/GetFullPath "target/refresh-nostrand")
                         ["nostrand.*.clj.dll" "magic.deps.*.clj.dll"]
                         {refs           any?
                          bin            any?
                          unity-compiler magic-deps-dll?})))
