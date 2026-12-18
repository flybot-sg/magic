/**
 *   Copyright (c) Rich Hickey. All rights reserved.
 *   The use and distribution terms for this software are covered by the
 *   Eclipse Public License 1.0 (http://opensource.org/licenses/eclipse-1.0.php)
 *   which can be found in the file epl-v10.html at the root of this distribution.
 *   By using this software in any fashion, you are agreeing to be bound by
 * 	 the terms of this license.
 *   You must not remove this notice, or any other, from this software.
 **/

/**
 *   Author: David Miller
 **/

using clojure.lang.TypeName2;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
// using clojure.lang.Runtime;
// using Microsoft.Scripting.Hosting;
using RTProperties = clojure.runtime.Properties;

namespace clojure.lang
{
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1506:AvoidExcessiveClassCoupling")]
    public static class RT
    {
        #region Default symbol-to-class map

        //simple-symbol->class
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly", MessageId = "DEFAULT")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly", MessageId = "IMPORTS")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1707:IdentifiersShouldNotContainUnderscores")]
        public static readonly IPersistentMap DEFAULT_IMPORTS = map(
            //classes
            Symbol.intern("AccessViolationException"), typeof(AccessViolationException),
            // Symbol.intern("ActivationContext"), typeof(ActivationContext),
            Symbol.intern("Activator"), typeof(Activator),
            Symbol.intern("AppDomain"), typeof(AppDomain),
            // Symbol.intern("AppDomainManager"), typeof(AppDomainManager),
            // Symbol.intern("AppDomainSetup"), typeof(AppDomainSetup),
            Symbol.intern("AppDomainUnloadedException"), typeof(AppDomainUnloadedException),
            Symbol.intern("ApplicationException"), typeof(ApplicationException),
            Symbol.intern("ApplicationId"), typeof(ApplicationId),
            // Symbol.intern("ApplicationIdentity"), typeof(ApplicationIdentity),
            Symbol.intern("ArgumentException"), typeof(ArgumentException),
            Symbol.intern("ArgumentNullException"), typeof(ArgumentNullException),
            Symbol.intern("ArgumentOutOfRangeException"), typeof(ArgumentOutOfRangeException),
            Symbol.intern("ArithmeticException"), typeof(ArithmeticException),
            Symbol.intern("Array"), typeof(Array),
            Symbol.intern("ArrayTypeMismatchException"), typeof(ArrayTypeMismatchException),
            Symbol.intern("AssemblyLoadEventArgs"), typeof(AssemblyLoadEventArgs),
            Symbol.intern("Attribute"), typeof(Attribute),
            Symbol.intern("AttributeUsageAttribute"), typeof(AttributeUsageAttribute),
            Symbol.intern("BadImageFormatException"), typeof(BadImageFormatException),
            Symbol.intern("BitConverter"), typeof(BitConverter),
            Symbol.intern("Buffer"), typeof(Buffer),
            Symbol.intern("CannotUnloadAppDomainException"), typeof(CannotUnloadAppDomainException),
            Symbol.intern("CharEnumerator"), typeof(CharEnumerator),
            Symbol.intern("CLSCompliantAttribute"), typeof(CLSCompliantAttribute),
            Symbol.intern("Console"), typeof(Console),
            Symbol.intern("ConsoleCancelEventArgs"), typeof(ConsoleCancelEventArgs),
            Symbol.intern("ContextBoundObject"), typeof(ContextBoundObject),
            //Symbol.intern("ContextMarshalException"), typeof(ContextMarshalException), -- obsolete
            Symbol.intern("ContextStaticAttribute"), typeof(ContextStaticAttribute),
            Symbol.intern("Convert"), typeof(Convert),
            Symbol.intern("DataMisalignedException"), typeof(DataMisalignedException),
            Symbol.intern("DBNull"), typeof(DBNull),
            Symbol.intern("Delegate"), typeof(Delegate),
            Symbol.intern("DivideByZeroException"), typeof(DivideByZeroException),
            Symbol.intern("DllNotFoundException"), typeof(DllNotFoundException),
            Symbol.intern("DuplicateWaitObjectException"), typeof(DuplicateWaitObjectException),
            Symbol.intern("EntryPointNotFoundException"), typeof(EntryPointNotFoundException),
            Symbol.intern("Enum"), typeof(Enum),
            Symbol.intern("Environment"), typeof(Environment),
            Symbol.intern("EventArgs"), typeof(EventArgs),
            Symbol.intern("Exception"), typeof(Exception),
#pragma warning disable 618
            Symbol.intern("ExecutionEngineException"), typeof(ExecutionEngineException),
#pragma warning restore 618
            Symbol.intern("FieldAccessException"), typeof(FieldAccessException),
            Symbol.intern("FileStyleUriParser"), typeof(FileStyleUriParser),
            Symbol.intern("FlagsAttribute"), typeof(FlagsAttribute),
            Symbol.intern("FormatException"), typeof(FormatException),
            Symbol.intern("FtpStyleUriParser"), typeof(FtpStyleUriParser),
            Symbol.intern("GC"), typeof(GC),
            Symbol.intern("GenericUriParser"), typeof(GenericUriParser),
            Symbol.intern("GopherStyleUriParser"), typeof(GopherStyleUriParser),
            Symbol.intern("HttpStyleUriParser"), typeof(HttpStyleUriParser),
            Symbol.intern("IndexOutOfRangeException"), typeof(IndexOutOfRangeException),
            Symbol.intern("InsufficientMemoryException"), typeof(InsufficientMemoryException),
            Symbol.intern("InvalidCastException"), typeof(InvalidCastException),
            Symbol.intern("InvalidOperationException"), typeof(InvalidOperationException),
            Symbol.intern("InvalidProgramException"), typeof(InvalidProgramException),
            Symbol.intern("InvalidTimeZoneException"), typeof(InvalidTimeZoneException),
            Symbol.intern("LdapStyleUriParser"), typeof(LdapStyleUriParser),
            Symbol.intern("LoaderOptimizationAttribute"), typeof(LoaderOptimizationAttribute),
            Symbol.intern("LocalDataStoreSlot"), typeof(LocalDataStoreSlot),
            Symbol.intern("MarshalByRefObject"), typeof(MarshalByRefObject),
            Symbol.intern("Math"), typeof(Math),
            Symbol.intern("MemberAccessException"), typeof(MemberAccessException),
            Symbol.intern("MethodAccessException"), typeof(MethodAccessException),
            Symbol.intern("MissingFieldException"), typeof(MissingFieldException),
            Symbol.intern("MissingMemberException"), typeof(MissingMemberException),
            Symbol.intern("MTAThreadAttribute"), typeof(MTAThreadAttribute),
            Symbol.intern("MulticastDelegate"), typeof(MulticastDelegate),
            Symbol.intern("MulticastNotSupportedException"), typeof(MulticastNotSupportedException),
            Symbol.intern("NetPipeStyleUriParser"), typeof(NetPipeStyleUriParser),
            Symbol.intern("NetTcpStyleUriParser"), typeof(NetTcpStyleUriParser),
            Symbol.intern("NewsStyleUriParser"), typeof(NewsStyleUriParser),
            Symbol.intern("NonSerializedAttribute"), typeof(NonSerializedAttribute),
            Symbol.intern("NotFiniteNumberException"), typeof(NotFiniteNumberException),
            Symbol.intern("NotImplementedException"), typeof(NotImplementedException),
            Symbol.intern("NotSupportedException"), typeof(NotSupportedException),
            Symbol.intern("Nullable"), typeof(Nullable),
            Symbol.intern("NullReferenceException"), typeof(NullReferenceException),
            Symbol.intern("Object"), typeof(Object),
            Symbol.intern("ObjectDisposedException"), typeof(ObjectDisposedException),
            Symbol.intern("ObsoleteAttribute"), typeof(ObsoleteAttribute),
            Symbol.intern("OperatingSystem"), typeof(OperatingSystem),
            Symbol.intern("OperationCanceledException"), typeof(OperationCanceledException),
            Symbol.intern("OutOfMemoryException"), typeof(OutOfMemoryException),
            Symbol.intern("OverflowException"), typeof(OverflowException),
            Symbol.intern("ParamArrayAttribute"), typeof(ParamArrayAttribute),
            Symbol.intern("PlatformNotSupportedException"), typeof(PlatformNotSupportedException),
            Symbol.intern("Random"), typeof(Random),
            Symbol.intern("RankException"), typeof(RankException),
            Symbol.intern("ResolveEventArgs"), typeof(ResolveEventArgs),
            Symbol.intern("SerializableAttribute"), typeof(SerializableAttribute),
            Symbol.intern("StackOverflowException"), typeof(StackOverflowException),
            Symbol.intern("STAThreadAttribute"), typeof(STAThreadAttribute),
            Symbol.intern("String"), typeof(String),
            Symbol.intern("StringComparer"), typeof(StringComparer),
            Symbol.intern("SystemException"), typeof(SystemException),
            Symbol.intern("ThreadStaticAttribute"), typeof(ThreadStaticAttribute),
            Symbol.intern("TimeoutException"), typeof(TimeoutException),
            Symbol.intern("TimeZone"), typeof(TimeZone),
            Symbol.intern("TimeZoneInfo"), typeof(TimeZoneInfo),
            Symbol.intern("TimeZoneNotFoundException"), typeof(TimeZoneNotFoundException),
            // Symbol.intern("TimeZoneInfo.AdjustmentRule"),typeof(TimeZoneInfo.AdjustmentRule),
            Symbol.intern("Type"), typeof(Type),
            Symbol.intern("TypeInitializationException"), typeof(TypeInitializationException),
            Symbol.intern("TypeLoadException"), typeof(TypeLoadException),
            Symbol.intern("TypeUnloadedException"), typeof(TypeUnloadedException),
            Symbol.intern("UnauthorizedAccessException"), typeof(UnauthorizedAccessException),
            Symbol.intern("UnhandledExceptionEventArgs"), typeof(UnhandledExceptionEventArgs),
            Symbol.intern("Uri"), typeof(Uri),
            Symbol.intern("UriBuilder"), typeof(UriBuilder),
            Symbol.intern("UriFormatException"), typeof(UriFormatException),
            Symbol.intern("UriParser"), typeof(UriParser),
            // Symbol.intern(""),typeof(UriTemplate),
            // Symbol.intern(""),typeof(UriTemplateEquivalenceComparer),
            // Symbol.intern(""),typeof(UriTemplateMatch),
            // Symbol.intern(""),typeof(UriTemplateMatchException),
            // Symbol.intern(""),typeof(UriTemplateTable),
            Symbol.intern("UriTypeConverter"), typeof(UriTypeConverter),
            Symbol.intern("ValueType"), typeof(ValueType),
            Symbol.intern("Version"), typeof(Version),
            Symbol.intern("WeakReference"), typeof(WeakReference),
            // structures/
            // Symbol.intern("ArgIterator"), typeof(ArgIterator),
            // Symbol.intern(""),typeof(ArraySegment<T>),
            Symbol.intern("Boolean"), typeof(Boolean),
            Symbol.intern("Byte"), typeof(Byte),
            Symbol.intern("Char"), typeof(Char),
            Symbol.intern("ConsoleKeyInfo"), typeof(ConsoleKeyInfo),
            Symbol.intern("DateTime"), typeof(DateTime),
            Symbol.intern("DateTimeOffset"), typeof(DateTimeOffset),
            Symbol.intern("Decimal"), typeof(Decimal),
            Symbol.intern("Double"), typeof(Double),
            Symbol.intern("Guid"), typeof(Guid),
            Symbol.intern("Int16"), typeof(Int16),
            Symbol.intern("Int32"), typeof(Int32),
            Symbol.intern("Int64"), typeof(Int64),
            Symbol.intern("IntPtr"), typeof(IntPtr),
            Symbol.intern("ModuleHandle"), typeof(ModuleHandle),
            // Symbol.intern(""),typeof(Nullable<T>),
            Symbol.intern("RuntimeArgumentHandle"), typeof(RuntimeArgumentHandle),
            Symbol.intern("RuntimeFieldHandle"), typeof(RuntimeFieldHandle),
            Symbol.intern("RuntimeMethodHandle"), typeof(RuntimeMethodHandle),
            Symbol.intern("RuntimeTypeHandle"), typeof(RuntimeTypeHandle),
            Symbol.intern("SByte"), typeof(SByte),
            Symbol.intern("Single"), typeof(Single),
            Symbol.intern("TimeSpan"), typeof(TimeSpan),
            Symbol.intern("TimeZoneInfo.TransitionTime"), typeof(TimeZoneInfo.TransitionTime),
            Symbol.intern("TypedReference"), typeof(TypedReference),
            Symbol.intern("UInt16"), typeof(UInt16),
            Symbol.intern("UInt32"), typeof(UInt32),
            Symbol.intern("UInt64"), typeof(UInt64),
            Symbol.intern("UIntPtr"), typeof(UIntPtr),
            // Symbol.intern(""),typeof(Void),
            // interfaces/
            //Symbol.intern("AppDomain"), typeof(AppDomain),
            // Symbol.intern("IAppDomainSetup"), typeof(IAppDomainSetup),
            Symbol.intern("IAsyncResult"), typeof(IAsyncResult),
            Symbol.intern("ICloneable"), typeof(ICloneable),
            Symbol.intern("IComparable"), typeof(IComparable),
            //Symbol.intern(""),typeof(IComparable<T>),
            Symbol.intern("IConvertible"), typeof(IConvertible),
            Symbol.intern("ICustomFormatter"), typeof(ICustomFormatter),
            Symbol.intern("IDisposable"), typeof(IDisposable),
            //Symbol.intern(""),typeof(IEquatable<T>),
            Symbol.intern("IFormatProvider"), typeof(IFormatProvider),
            Symbol.intern("IFormattable"), typeof(IFormattable),
            Symbol.intern("IServiceProvider"), typeof(IServiceProvider),
            // delegates/
            Symbol.intern("Action"), typeof(Action),
            // Symbol.intern(""),typeof(Action<T>/
            // Symbol.intern(""),typeof(Action<T1,T2>/
            // Symbol.intern(""),typeof(Action<T1,T2,T3>/
            // Symbol.intern(""),typeof(Action<T1,T2,T3,T4>/
            // Symbol.intern("AppDomainInitializer"), typeof(AppDomainInitializer),
            Symbol.intern("AssemblyLoadEventHandler"), typeof(AssemblyLoadEventHandler),
            Symbol.intern("AsyncCallback"), typeof(AsyncCallback),
            // Symbol.intern(""),typeof(Comparison<T>),
            Symbol.intern("ConsoleCancelEventHandler"), typeof(ConsoleCancelEventHandler),
            //Symbol.intern(""),typeof(Converter<TInput,TOutput>),
            // Symbol.intern("CrossAppDomainDelegate"), typeof(CrossAppDomainDelegate),
            Symbol.intern("EventHandler"), typeof(EventHandler),
            // Symbol.intern(""),typeof(EventHandler<TEventArgs>),
            // Symbol.intern(""),typeof(Func<TResult>),
            // Symbol.intern(""),typeof(Func<T,TResult>/
            // Symbol.intern(""),typeof(Func<T1, T2, TResult>/
            // Symbol.intern(""),typeof(Func<T1, T2, T3, TResult>/
            // FSymbol.intern(""),typeof(Func<T1, T2, T3, T4, TResult>/
            // Symbol.intern(""),typeof(Predicate<T>),
            Symbol.intern("ResolveEventHandler"), typeof(ResolveEventHandler),
            Symbol.intern("UnhandledExceptionEventHandler"), typeof(UnhandledExceptionEventHandler),
            // Enumerations/
            // Symbol.intern("ActivationContext.ContextForm"), typeof(ActivationContext.ContextForm),
            // Symbol.intern("AppDomainManagerInitializationOptions"), typeof(AppDomainManagerInitializationOptions),
            Symbol.intern("AttributeTargets"), typeof(AttributeTargets),
            Symbol.intern("Base64FormattingOptions"), typeof(Base64FormattingOptions),
            Symbol.intern("ConsoleColor"), typeof(ConsoleColor),
            Symbol.intern("ConsoleKey"), typeof(ConsoleKey),
            Symbol.intern("ConsoleModifiers"), typeof(ConsoleModifiers),
            Symbol.intern("ConsoleSpecialKey"), typeof(ConsoleSpecialKey),
            Symbol.intern("DateTimeKind"), typeof(DateTimeKind),
            Symbol.intern("DayOfWeek"), typeof(DayOfWeek),
            Symbol.intern("Environment.SpecialFolder"), typeof(Environment.SpecialFolder),
            Symbol.intern("EnvironmentVariableTarget"), typeof(EnvironmentVariableTarget),
            Symbol.intern("GCCollectionMode"), typeof(GCCollectionMode),
            Symbol.intern("GenericUriParserOptions"), typeof(GenericUriParserOptions),
            Symbol.intern("LoaderOptimization"), typeof(LoaderOptimization),
            Symbol.intern("MidpointRounding"), typeof(MidpointRounding),
            Symbol.intern("PlatformID"), typeof(PlatformID),
            Symbol.intern("StringComparison"), typeof(StringComparison),
            Symbol.intern("StringSplitOptions"), typeof(StringSplitOptions),
            Symbol.intern("TypeCode"), typeof(TypeCode),
            Symbol.intern("UriComponents"), typeof(UriComponents),
            Symbol.intern("UriFormat"), typeof(UriFormat),
            Symbol.intern("UriHostNameType"), typeof(UriHostNameType),
            // Symbol.intern("UriIdnScope"), typeof(UriIdnScope),
            Symbol.intern("UriKind"), typeof(UriKind),
            Symbol.intern("UriPartial"), typeof(UriPartial),
            // ADDED THESE TO SUPPORT THE BOOTSTRAPPING IN THE JAVA CORE.CLJ
            Symbol.intern("StringBuilder"), typeof(StringBuilder),
            Symbol.intern("BigInteger"), typeof(clojure.lang.BigInteger),
            Symbol.intern("BigDecimal"), typeof(clojure.lang.BigDecimal)
            //Symbol.intern("Environment"), typeof(System.Environment)
     );

        #endregion

        #region Some misc. goodies

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Security", "CA2105:ArrayFieldsShouldNotBeReadOnly")]
        public static readonly object[] EmptyObjectArray = new Object[] { };

        static RTProperties _versionProperties = new RTProperties();

        public static RTProperties GetVersionProperties() { return _versionProperties; }

        // Note that we name the environment variable such that it can be
        // directly manipulated as a POSIX shell identifier, which is useful
        // for folks using Cygwin and its ilk.
        public const string ClojureLoadPathString = "CLOJURE_LOAD_PATH";

        #endregion

        #region  It's true (or not)

        // The JVM version has these to provide standard boxed values for true/false.
        // I've tried it in the CLR version, two ways: with the types of the as bool and the types as Object.
        // Very little difference between those.
        // However, getting rid of them entirely speeds up compilation by about 25%.
        // Thus, I'm thinking boxing bools is less expensive than a static field lookup.

        //public static readonly Object T = true;//Keyword.intern(Symbol.intern(null, "t"));
        //public static readonly Object F = false;//Keyword.intern(Symbol.intern(null, "t"));

        public static bool IsTrue(object o)
        {
            if (o == null)
                return false;
            if (o is Boolean)
                return (Boolean)o;
            else
                return true;
        }

        #endregion

        #region Predefined namespaces

        // We need this initialization to happen earlier than most of the Var inits.
        public static readonly Namespace ClojureNamespace 
            = Namespace.findOrCreate(Symbol.intern("clojure.core"));

        #endregion

        #region Useful Keywords

        public static readonly Keyword TagKey 
            = Keyword.intern(null, "tag");

        public static readonly Keyword ParamTagsKey
            = Keyword.intern(null, "param-tags");

        public static readonly Keyword ConstKey
            = Keyword.intern(null, "const");

        public static readonly Keyword LineKey 
            = Keyword.intern(null, "line");

        public static readonly Keyword ColumnKey
            = Keyword.intern(null, "column");

        public static readonly Keyword FileKey
            = Keyword.intern(null, "file");

        public static readonly Keyword SourceSpanKey
            = Keyword.intern(null, "source-span");

        public static readonly Keyword StartLineKey
            = Keyword.intern(null, "start-line");

        public static readonly Keyword StartColumnKey
            = Keyword.intern(null, "start-column");

        public static readonly Keyword EndLineKey
            = Keyword.intern(null, "end-line");
        
        public static readonly Keyword EndColumnKey
            = Keyword.intern(null, "end-column");

        public static readonly Keyword DeclaredKey
            = Keyword.intern(null, "declared");

        public static readonly Keyword DocKey
            = Keyword.intern(null, "doc");

        #endregion

        #region Vars (namespace-related)

        public static readonly Var CurrentNSVar
            = Var.intern(ClojureNamespace, Symbol.intern("*ns*"), ClojureNamespace).setDynamic();


        public static readonly Var InNSVar
            //= Var.intern(CLOJURE_NS, Symbol.intern("in-ns"), RT.F);
            = Var.intern(ClojureNamespace, Symbol.intern("in-ns"), false);

        public static readonly Var NSVar 
            //= Var.intern(CLOJURE_NS, Symbol.intern("ns"), RT.F);
            = Var.intern(ClojureNamespace, Symbol.intern("ns"), false);

        #endregion

        #region Vars (I/O-related)

        public static readonly Var OutVar 
            = Var.intern(ClojureNamespace, Symbol.intern("*out*"), System.Console.Out).setDynamic();
        
        public static readonly Var ErrVar
            = Var.intern(ClojureNamespace, Symbol.intern("*err*"), System.Console.Error).setDynamic();

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1702:CompoundWordsShouldBeCasedCorrectly")]
        public static readonly Var InVar =
            Var.intern(ClojureNamespace, Symbol.intern("*in*"),
            new clojure.lang.LineNumberingTextReader(System.Console.In)).setDynamic();

        static readonly Var PrintReadablyVar
            //= Var.intern(CLOJURE_NS, Symbol.intern("*print-readably*"), RT.T);
            = Var.intern(ClojureNamespace, Symbol.intern("*print-readably*"), true).setDynamic();
        
        public static readonly Var PrintMetaVar 
            //= Var.intern(CLOJURE_NS, Symbol.intern("*print-meta*"), RT.F);
            = Var.intern(ClojureNamespace, Symbol.intern("*print-meta*"), false).setDynamic();
        
        public static readonly Var PrintDupVar 
            //= Var.intern(CLOJURE_NS, Symbol.intern("*print-dup*"), RT.F);
            = Var.intern(ClojureNamespace, Symbol.intern("*print-dup*"), false).setDynamic();

        // We need this Var initializaed early on, I'm willing to waste the local init overhead to keep the code here with the others.
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1823:AvoidUnusedPrivateFields")]
        static readonly Var FlushOnNewlineVar
            //= Var.intern(CLOJURE_NS, Symbol.intern("*flush-on-newline*"), RT.T);
            = Var.intern(ClojureNamespace, Symbol.intern("*flush-on-newline*"), true).setDynamic();

        static readonly Var PrintInitializedVar 
            = Var.intern(ClojureNamespace, Symbol.intern("print-initialized"));
        
        static readonly Var PrOnVar 
            = Var.intern(ClojureNamespace, Symbol.intern("pr-on"));

        public static readonly Var AllowSymbolEscapeVar
            = Var.intern(ClojureNamespace, Symbol.intern("*allow-symbol-escape*"), true).setDynamic();

        #endregion

        #region Vars (miscellaneous)

        public static readonly Var AllowUnresolvedVarsVar
            //= Var.intern(CLOJURE_NS, Symbol.intern("*allow-unresolved-vars*"), RT.F);
            = Var.intern(ClojureNamespace, Symbol.intern("*allow-unresolved-vars*"), false).setDynamic();

        public static readonly Var ReaderResolverVar
            = Var.intern(ClojureNamespace, Symbol.intern("*reader-resolver*"), null).setDynamic();

        public static readonly Var WarnOnReflectionVar
            //= Var.intern(CLOJURE_NS, Symbol.intern("*warn-on-reflection*"), RT.F);
            = Var.intern(ClojureNamespace, Symbol.intern("*warn-on-reflection*"), false).setDynamic();
 
        //public static readonly Var MACRO_META 
        //    = Var.intern(CLOJURE_NS, Symbol.intern("*macro-meta*"), null);

        public static readonly Var MathContextVar
            = Var.intern(ClojureNamespace, Symbol.intern("*math-context*"), null).setDynamic();
        
        public static readonly Var AgentVar
            = Var.intern(ClojureNamespace, Symbol.intern("*agent*"), null).setDynamic();

        static Object _readeval = ReadTrueFalseUnknown(Environment.GetEnvironmentVariable("CLOJURE_READ_EVAL") ?? Environment.GetEnvironmentVariable("clojure.read.eval") ?? "true");
            
        public static readonly Var ReadEvalVar
            = Var.intern(ClojureNamespace, Symbol.intern("*read-eval*"),_readeval).setDynamic();

        public static readonly Var DataReadersVar
            = Var.intern(ClojureNamespace, Symbol.intern("*data-readers*"), RT.map()).setDynamic();

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly", MessageId = "Fn")]
        public static readonly Var DefaultDataReaderFnVar
            = Var.intern(ClojureNamespace, Symbol.intern("*default-data-reader-fn*"), RT.map());

        public static readonly Var DefaultDataReadersVar
           = Var.intern(ClojureNamespace, Symbol.intern("default-data-readers"), RT.map());

        public static readonly Var SuppressReadVar 
            = Var.intern(ClojureNamespace, Symbol.intern("*suppress-read*"), null).setDynamic();

        public static readonly Var AssertVar
            //= Var.intern(CLOJURE_NS, Symbol.intern("*assert*"), RT.T);
            = Var.intern(ClojureNamespace, Symbol.intern("*assert*"), true).setDynamic();

        public static readonly Var CmdLineArgsVar
            = Var.intern(ClojureNamespace, Symbol.intern("*command-line-args*"), null).setDynamic();

        public static readonly Var UseContextClassloaderVar
            //= Var.intern(CLOJURE_NS, Symbol.intern("*use-context-classloader*"), RT.T);
            = Var.intern(ClojureNamespace, Symbol.intern("*use-context-classloader*"), true).setDynamic();

        // boolean
        public static readonly Var UncheckedMathVar = Var.intern(Namespace.findOrCreate(Symbol.intern("clojure.core")),
            Symbol.intern("*unchecked-math*"), false).setDynamic();

        #endregion

        #region Bootstrap Dynamic Var Functions

        // a number of functions need to be provided by the host by 
        // dynamically binding vars. they will throw NotSupportedException by
        // default. these were put in place to break any dependency between
        // the clojure libraries and the clojure compiler to ease integration
        // with MAGIC.
        // -nasser

        internal class DefaultHostFunction : AFn
        {
            string message;
            public DefaultHostFunction(string varName) { this.message = String.Format("Bind the var {0} to enable this functionality.", varName); }
            public override object invoke() { throw new NotSupportedException(message); }
            public override object invoke(object a) { throw new NotSupportedException(message); }
            public override object invoke(object a, object b) { throw new NotSupportedException(message); }
            public override object invoke(object a, object b, object c) { throw new NotSupportedException(message); }
            public override object invoke(object a, object b, object c, object d) { throw new NotSupportedException(message); }
        }

        // ^object [^Type type ^objects args]
        internal static readonly Var EvalReaderInvokeConstructorVar
            = Var.intern(Namespace.findOrCreate(Symbol.intern("clojure.core")),
                Symbol.intern("*read-eval-invoke-constructor*"), 
                new DefaultHostFunction("clojure.core/*read-eval-invoke-constructor*")).setDynamic();  

        // ^object [^Type type ^string method-name ^objects args]
        internal static readonly Var EvalReaderInvokeStaticMethodVar
            = Var.intern(Namespace.findOrCreate(Symbol.intern("clojure.core")),
                Symbol.intern("*read-eval-invoke-static-method*"), 
                new DefaultHostFunction("clojure.core/*read-eval-invoke-static-method*")).setDynamic();  

        static readonly Var LoadVar = var("clojure.core", "-load");

        #endregion

        #region  Clojure-environment IFns needing support

        static readonly Symbol InNsSymbol = Symbol.intern("in-ns");

        sealed class InNamespaceFn : AFn
        {
            public override object invoke(object arg1)
            {
                Symbol nsname = (Symbol)arg1;
                Namespace ns = Namespace.findOrCreate(nsname);
                CurrentNSVar.set(ns);
                return ns;
            }
        }

        //static readonly Symbol IDENTICAL = Symbol.intern("identical?");

        //sealed class IdenticalFn : AFn
        //{
        //    public override object invoke(object arg1, object arg2)
        //    {
        //        //return Object.ReferenceEquals(arg1, arg2) ? RT.T : RT.F;
        //        if ( arg1 is ValueType )
        //            //return arg1.Equals(arg2) ? RT.T : RT.F;
        //            return arg1.Equals(arg2);
        //        else
        //            //return arg1 == arg2 ? RT.T : RT.F;
        //            return arg1 == arg2;
        //    }
        //}

        static readonly Symbol LoadFileSymbol = Symbol.intern("load-file");

        sealed class LoadFileFn : AFn
        {
            public override object invoke(object arg1)
            {
                return Compiler.loadFile(arg1.ToString());
            }
        }

        #endregion

        #region Initialization

        [ThreadStatic]
        static bool _isResolving;

        static Assembly ResolveAssembly(object sender, ResolveEventArgs args)
        {
            if (_isResolving)
                return null;

            _isResolving = true;
            try
            {
                AssemblyName asmName = new(args.Name);
                var name = asmName.Name;

                // 1. Embedded resources (existing behavior)
                var stream = GetEmbeddedResourceStream(name, out _);
                if (stream == null)
                    stream = GetEmbeddedResourceStream(name + ".dll", out _);
                if (stream != null)
                    return Assembly.Load(ReadStreamBytes(stream));

                // 2. Check _runtimeAssemblyNames (DependencyContext + TRUSTED_PLATFORM_ASSEMBLIES)
                var runtimeNames = _runtimeAssemblyNames.Value;
                if (runtimeNames.TryGetValue(asmName, out var runtimePath)
                    && !string.IsNullOrWhiteSpace(runtimePath))
                {
                    try { return Assembly.LoadFrom(runtimePath); }
                    catch { /* Assembly may be corrupt or version-mismatched; fall through */ }
                }

                // 3. Probe the app's base directory
                var probePath = Path.Combine(AppContext.BaseDirectory, name + ".dll");
                if (File.Exists(probePath))
                {
                    try { return Assembly.LoadFrom(probePath); }
                    catch { /* File exists but isn't loadable; give up */ }
                }

                return null;
            }
            finally
            {
                _isResolving = false;
            }
        }

#if MONO
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2211:NonConstantFieldsShouldNotBeVisible")]
        public static bool checkSpecAsserts = ReadTrueFalseDefault(Environment.GetEnvironmentVariable("CLOJURE_SPEC_CHECK_ASSERTS"), false);
#else
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2211:NonConstantFieldsShouldNotBeVisible")]
        public static bool checkSpecAsserts = ReadTrueFalseDefault(Environment.GetEnvironmentVariable("clojure.spec.check-asserts"), false);
#endif

#if MONO
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2211:NonConstantFieldsShouldNotBeVisible")]
        public static bool instrumentMacros = !ReadTrueFalseDefault(Environment.GetEnvironmentVariable("CLOJURE_SPEC_SKIP_MACROS"), false);
#else
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Usage", "CA2211:NonConstantFieldsShouldNotBeVisible")]
        public static bool instrumentMacros = !ReadTrueFalseDefault(Environment.GetEnvironmentVariable("clojure.spec.skip-macros"), false);
#endif

        private static bool BOOTSTRAPPED = false; // Initialize's guard; upstream's static constructor needs none

        // Upstream's static RT(), made explicit: the host loads the .clj.dlls first, and
        // clojure.core is initialised from its init type. Init runs the rest.
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1506:AvoidExcessiveClassCoupling"), System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1810:InitializeReferenceTypeStaticFieldsInline")]
        [MethodImpl(MethodImplOptions.Synchronized)]
        public static void Initialize()
        {
            if (BOOTSTRAPPED) { return; } else { BOOTSTRAPPED = true; }

            AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;

            // TODO: Check for existence of ClojureContext.Default before doing this?

            // ScriptRuntimeSetup setup = new ScriptRuntimeSetup();
            // LanguageSetup lsetup = new LanguageSetup(
            //     typeof(ClojureContext).AssemblyQualifiedName,
            //     ClojureContext.ClojureDisplayName,
            //     ClojureContext.ClojureNames.Split(new Char[] { ';' }),
            //     ClojureContext.ClojureFileExtensions.Split(new Char[] { ';' }));


            // setup.LanguageSetups.Add(lsetup);
            // ScriptRuntime env = new ScriptRuntime(setup);
            // env.GetEngine("clj");


            _versionProperties.LoadFromString("version=1.10.0-master-SNAPSHOT");  /// clojure.lang.Properties.Resources.version

            Keyword arglistskw = Keyword.intern(null, "arglists");
            Symbol namesym = Symbol.intern("name");

            OutVar.Tag = Symbol.intern("System.IO.TextWriter");

            CurrentNSVar.Tag = Symbol.intern("clojure.lang.Namespace");

            AgentVar.setMeta(map(DocKey, "The agent currently running an action on this thread, else nil."));
            AgentVar.Tag = Symbol.intern("clojure.lang.Agent");

            // We don't have MathContext (yet)
            //MATH_CONTEXT.Tag = Symbol.intern("java.math.MathContext");

            //// during bootstrap, ns same as in-ns
            //Var nv = Var.intern(CLOJURE_NS, NAMESPACE, new InNamespaceFn());
            // Var nv = Var.intern(ClojureNamespace, NsSymbol, new BootNamespaceFN());
            // nv.setMacro();

            Var v;
            v = Var.intern(ClojureNamespace, InNsSymbol, new InNamespaceFn());
            v.setMeta(map(DocKey, "Sets *ns* to the namespace named by the symbol, creating it if needed.",
                arglistskw, list(vector(namesym))));

            v = Var.intern(ClojureNamespace, LoadFileSymbol, new LoadFileFn());
            v.setMeta(map(DocKey, "Sequentially read and evaluate the set of forms contained in the file.",
                arglistskw, list(vector(namesym))));

            //v = Var.intern(CLOJURE_NS, IDENTICAL, new IdenticalFn());
            //v.setMeta(map(dockw, "tests if 2 arguments are the same object",
            //    arglistskw, list(vector(Symbol.intern("x"), Symbol.intern("y")))));

            if (!TryLoadInitType("clojure/core"))
                throw new InvalidOperationException(
                    "clojure.core is not loaded: no loaded assembly holds the clojure/core init type.");
        }

        // public static void LoadSpecCode()
        // {
        //     try
        //     {
        //         Var.pushThreadBindings(RT.map(Compiler.CompileFilesVar, false));
        //         // We need to prevent loading more than once.
        //         IFn require = clojure.clr.api.Clojure.var("clojure.core", "require");
        //         require.invoke(clojure.clr.api.Clojure.read("clojure.spec.alpha"));
        //         require.invoke(clojure.clr.api.Clojure.read("clojure.core.specs.alpha"));
        //         //load("clojure/spec/alpha");
        //         //load("clojure/core/specs/alpha");
        //     }
        //     finally
        //     {
        //         Var.popThreadBindings();
        //     }
        // }

        // The host loads magic.api.clj.dll; this only runs its init type.
        public static void UseMagicCompiler()
        {
            if (!TryLoadInitType("magic/api"))
                throw new InvalidOperationException(
                    "The MAGIC compiler is not loaded: no loaded assembly holds the magic/api init type.");

            Compiler.Backend = (ICompilerBackend)var("magic.api", "backend").deref();
        }

        // A host calls it once its load path is set, so user.clj can be found.
        public static void Init()
        {
            DoInit();
        }

        private static bool INIT = false; // init guard

        [MethodImpl(MethodImplOptions.Synchronized)]
        static void DoInit()
        {
            if (INIT) { return; } else { INIT = true; }

            // Upstream's static constructor has bootstrapped by now
            Initialize();

            // Upstream loads clojure.spec.alpha.dll and clojure.core.specs.alpha.dll here;
            // MAGIC loads them only when required.

            PostBootstrapInit();
        }

        public static void PostBootstrapInit()
        {
            Var.pushThreadBindings(
                RT.mapUniqueKeys(CurrentNSVar, CurrentNSVar.deref(),
                WarnOnReflectionVar, WarnOnReflectionVar.deref(),
                RT.UncheckedMathVar, RT.UncheckedMathVar.deref()));
            try
            {
                Symbol USER = Symbol.intern("user");
                Symbol CLOJURE = Symbol.intern("clojure.core");

                Var in_ns = var("clojure.core", "in-ns");
                Var refer = var("clojure.core", "refer");
                in_ns.invoke(USER);
                refer.invoke(CLOJURE);
                MaybeLoadCljScript("user.cljr");
                MaybeLoadCljScript("user.cljc");
                MaybeLoadCljScript("user.clj");

                // start socket servers
                // Var require = var("clojure.core", "require");
                // Symbol SERVER = Symbol.intern("clojure.core.server");
                // require.invoke(SERVER);
                // Var start_servers = var("clojure.core.server", "start-servers");
                // start_servers.invoke(Environment.GetEnvironmentVariables());
            }
            finally
            {
                Var.popThreadBindings();
            }
        }

        #endregion

        #region Id generation

        // This is AtomicInteger in the JVM version.
        // The only place accessed is in nextID, so seems unnecessary.
        private static int _id;

        // initial-lowercase name, used in core.clj
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int nextID()
        {
            return Interlocked.Increment(ref _id);
        }

        #endregion

        #region Keyword support

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static Keyword keyword(string ns, string name)
        {
            return Keyword.intern((Symbol.intern(ns, name)));
        }

        #endregion

        #region Var support

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public Var var(String ns, String name)
        {
            return Var.intern(Namespace.findOrCreate(Symbol.intern(null, ns)), Symbol.intern(null, name));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public Var var(String ns, String name, Object init)
        {
            return Var.intern(Namespace.findOrCreate(Symbol.intern(null, ns)), Symbol.intern(null, name), init);
        }

        #endregion

        #region Collections support

        private const int CHUNK_SIZE = 32;
        
        // Because of the need to look before you leap (make sure one element exists)
        // this is more complicated than the JVM version:  In JVM-land, you can hasNext before you move.

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq chunkEnumeratorSeq(IEnumerator iter)
        {
            if (!iter.MoveNext())
                return null;

            return PrimedChunkEnumeratorSeq(iter);
        }

        private static ISeq PrimedChunkEnumeratorSeq(IEnumerator iter)
        {
            return new LazySeq(new ChunkEnumeratorSeqHelper(iter));
        }

        private class ChunkEnumeratorSeqHelper : AFn
        {
            IEnumerator _iter;

            public ChunkEnumeratorSeqHelper(IEnumerator iter)
            {
                _iter = iter;
            }

            // Assumes MoveNext has already been called on _iter.
            public override object invoke()
            {
                object[] arr = new object[CHUNK_SIZE];
                bool more = true;
                int n = 0;
                for (; n < CHUNK_SIZE && more; ++n)
                {
                    arr[n] = _iter.Current;
                    more = _iter.MoveNext();
                }

                return new ChunkedCons(new ArrayChunk(arr, 0, n), more ?  PrimedChunkEnumeratorSeq(_iter) : null);
            }
        }


        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq seq(object coll)
        {
            ASeq aseq = coll as ASeq;
            if (aseq != null)
                return aseq;

            LazySeq lseq = coll as LazySeq;
            if (lseq != null)
                return lseq.seq();
            else
                return seqFrom(coll);
        }

        // N.B. canSeq must be kept in sync with this!
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        private static ISeq seqFrom(object coll)
        {
            if (coll == null)
                return null;

            Seqable seq = coll as Seqable;
            if (seq != null)
                return seq.seq();

            if (coll.GetType().IsArray)
                return ArraySeq.createFromObject(coll);

            String str = coll as String;
            if (str != null)
                return StringSeq.create(str);

            IEnumerable ie = coll as IEnumerable;
            if (ie != null)  // java: Iterable  -- reordered clauses so others take precedence.
                return chunkEnumeratorSeq(ie.GetEnumerator());            // chunkIteratorSeq

            // The equivalent for Java:Map is IDictionary.  IDictionary is IEnumerable, so is handled above.
            //else if(coll isntanceof Map)  
            //     return seq(((Map) coll).entrySet());
            // Used to be in the java version:
            //else if (coll is IEnumerator)  // java: Iterator
            //    return EnumeratorSeq.create((IEnumerator)coll);

            throw new ArgumentException("Don't know how to create ISeq from: " + coll.GetType().FullName);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly", MessageId = "can")]
        static public bool canSeq(object coll)
        {
            return coll == null
                || coll is ISeq
                || coll is Seqable
                || coll.GetType().IsArray
                || coll is String
                || coll is IEnumerable;
        }
        static IEnumerable NullIterator()
        {
            yield break;
        }

        static IEnumerable StringIterator(string str)
        {
            for (int i = 0; i < str.Length; i++)
                yield return str[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static IEnumerator iter(Object coll)
        {
            if (coll == null)
                return NullIterator().GetEnumerator();

            // handled by IEnumerable case above
            IDictionary dict = coll as IDictionary;
            if (dict != null)
                return dict.GetEnumerator();

            IEnumerable able = coll as IEnumerable;  // reordered
            if (able != null)
                return able.GetEnumerator();

            string str = coll as string;
            if (str != null)
                return StringIterator(str).GetEnumerator();

            if (coll.GetType().IsArray)
                return ArrayIter.createFromObject(coll);

            return iter(seq(coll));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object seqOrElse(object o)
        {
            return seq(o) == null ? null : o;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq keys(object coll)
        {
            IPersistentMap ipm = coll as IPersistentMap;
            if (ipm != null)
                return APersistentMap.KeySeq.createFromMap(ipm);
            return APersistentMap.KeySeq.create(seq(coll));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq vals(object coll)
        {
            IPersistentMap ipm = coll as IPersistentMap;
            if (ipm != null)
                return APersistentMap.ValSeq.createFromMap(ipm);
            return APersistentMap.ValSeq.create(seq(coll));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static IPersistentMap meta(object x)
        {
            IMeta m = x as IMeta;
            return m != null ? m.meta() : null;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static int count(object o)
        {
            Counted c = o as Counted;
            return c != null ? c.count() : CountFrom(Util.Ret1(o,o=null));
        }

        static int CountFrom(object o)
        {
            if (o == null)
                return 0;

            if (o is IPersistentCollection)
            {
                ISeq s = seq(o);
                o = null;
                int i = 0;
                for (; s != null; s = s.next())
                {
                    if (s is Counted)
                        return i + s.count();
                    i++;
                }
                return i;
            }

            String str = o as string;
            if (str != null)
                return str.Length;

            ICollection c = o as ICollection;
            if (c != null)
                return c.Count;

            IDictionary d = o as IDictionary;
            if (d != null)
                return d.Count;

            if (o is DictionaryEntry)
                return 2;

            if (o.GetType().IsGenericType && o.GetType().Name == "KeyValuePair`2")
                return 2;

            Array a = o as Array;
            if (a != null)
                return a.GetLength(0);

            throw new InvalidOperationException("count not supported on this type: " + Util.NameForType(o.GetType()));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static IPersistentCollection conj(IPersistentCollection coll, Object x)
        {
            if (coll == null)
                return new PersistentList(x);
            return coll.cons(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq cons(object x, object coll)
        {
            if (coll == null)
                return new PersistentList(x);

            ISeq s = coll as ISeq;

            if (s != null)
                return new Cons(x, s);

            return new Cons(x, seq(coll));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object first(object x)
        {
            ISeq seq = x as ISeq ?? RT.seq(x);

            if (seq == null)
                return null;

            return seq.first();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object second(object x)
        {
            return first(next(x));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object third(object x)
        {
            return first(next(next(x)));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object fourth(object x)
        {
            return first(next(next(next(x))));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq next(object x)
        {
            ISeq seq = (x as ISeq) ?? RT.seq(x);

            if (seq == null)
                return null;

            return seq.next();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq more(object x)
        {
            ISeq seq = x as ISeq ?? RT.seq(x);

            if (seq == null)
                return PersistentList.EMPTY;

            return seq.more();
        }



        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object peek(object x)
        {
            return x == null
                ? null
                : ((IPersistentStack)x).peek();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object pop(object x)
        {
            return x == null
                ? null
                : ((IPersistentStack)x).pop();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public Object get(Object coll, Object key)
        {
            ILookup ilu = coll as ILookup;

            if (ilu != null)
                return ilu.valAt(key);

            return GetFrom(coll, key);
        }

        static object GetFrom(object coll, object key)
        {
            if (coll == null)
                return null;

            IDictionary m = coll as IDictionary;
            if (m != null)
                return m[key];


            IPersistentSet set = coll as IPersistentSet;
            if (set != null)
                return set.get(key);
            

            if (Util.IsNumeric(key) && (coll is string || coll.GetType().IsArray))
            {
                int n = Util.ConvertToInt(key);
                return n >= 0 && n < count(coll) ? nth(coll, n) : null;
            }

            ITransientSet tset = coll as ITransientSet;
            if (tset != null)
                return tset.get(key);
            
            return null;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public Object get(Object coll, Object key, Object notFound)
        {
            ILookup ilu = coll as ILookup;

             if (ilu != null)
                return ilu.valAt(key,notFound);

            return GetFrom(coll, key, notFound);
        }

        static object GetFrom(object coll, object key, object notFound)
        {
           if (coll == null)
                return notFound;

                IDictionary m = coll as IDictionary;

            if (m != null)
            {
                if (m.Contains(key))
                    return m[key];
                return notFound;
            }

            IPersistentSet set = coll as IPersistentSet;
            if (set != null)
            {
                if (set.contains(key))
                    return set.get(key);
                return notFound;
            }
            
            if (Util.IsNumeric(key) && (coll is string || coll.GetType().IsArray))
            {
                int n = Util.ConvertToInt(key);
                return n >= 0 && n < count(coll) ? nth(coll, n) : notFound;
            }

            ITransientSet tset = coll as ITransientSet;
            if ( tset != null )
            {
                if (tset.contains(key))
                    return tset.get(key);
                return notFound;
            }
            
            return notFound;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static Associative assoc(object coll, object key, Object val)
        {
            if (coll == null)
                return new PersistentArrayMap(new object[] { key, val });
            return ((Associative)coll).assoc(key, val);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object contains(object coll, object key)
        {
            if (coll == null)
                //return RT.F;
                return false;

            Associative assoc = coll as Associative;
            if (assoc != null)
                //return ((Associative)coll).containsKey(key) ? RT.T : RT.F;
                return assoc.containsKey(key);

            IPersistentSet set = coll as IPersistentSet;
            if (set != null)
                //return ((IPersistentSet)coll).contains(key) ? RT.T : RT.F;
                return set.contains(key);


            IDictionary m = coll as IDictionary;
            if (m != null)
            {
                //return m.Contains(key) ? RT.T : RT.F;
                return key != null && m.Contains(key);
            }
            
            // TODO: Make this work for ISet<T> no matter the T
            ISet<Object> iso = coll as ISet<Object>;
            if (iso != null )
            {
                // return  iso.Contains(key) ? RT.T : RT.F;
                return iso.Contains(key);
            }

            if (Util.IsNumeric(key) && (coll is String || coll.GetType().IsArray))
            {
                int n = Util.ConvertToInt(key);
                return n >= 0 && n < count(coll);
            }

            ITransientSet tset = coll as ITransientSet;
            if (tset != null)
                return tset.contains(key);  // RT.T, RT.F

            ITransientAssociative2 ta2 = coll as ITransientAssociative2;
            if (ta2 != null)
                return ta2.containsKey(key);    // RT.T, RT.F

            throw new ArgumentException("contains? not supported on type: " + coll.GetType().Name);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object find(object coll, object key)
        {
            if (coll == null)
                return null;

            Associative assoc = coll as Associative;
            if (assoc != null)
                return assoc.entryAt(key);

            IDictionary m = coll as IDictionary;
            if (m != null)
            {
                if (m.Contains(key))
                    return MapEntry.create(key, m[key]);
                return null;
            }

            ITransientAssociative2 ta2 = coll as ITransientAssociative2;
            if (ta2 != null)
                return ta2.entryAt(key);

            return null;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object dissoc(object coll, object key)
        {
            return coll == null
                ? null
                : ((IPersistentMap)coll).without(key);
        }

        //static public Object nth(object coll, long n)
        //{
        //    return nth(coll, (int)n);
        //}

        static public bool SupportsRandomAccess(object coll)
        {
            return coll is Indexed ||
                coll == null ||
                coll is String ||
                coll.GetType().IsArray ||
                coll is IList ||
                coll is DictionaryEntry ||
                coll is IMapEntry ||
                coll is JReMatcher ||
                coll is Match ||
                (coll.GetType().IsGenericType && coll.GetType().Name == "KeyValuePair`2");
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public Object nth(object coll, int n)
        {
            Indexed indexed = coll as Indexed;

            if (indexed != null)
                return indexed.nth((int)n);

            return NthFrom(Util.Ret1(coll, coll = null), (int)n);
        }

        static object NthFrom(object coll, int n)
        {
            if (coll == null)
                return null;

            String str = coll as String; 
            if (str != null)
                return str[n];

            if (coll.GetType().IsArray)
                return ((Array)coll).GetValue(n);

            // Java has RandomAccess here.  CLR has no equiv.
            // Trying to replace it with IList caused some real problems,  See the fix in ASeq.

            IList ilist = coll as IList;
            if (ilist != null)
                return ilist[n];

            JReMatcher jrem = coll as JReMatcher;
            if (jrem != null)
                return jrem.group(n);

            Match match = coll as Match;
            if (match != null)
                return match.Groups[n];
            
            if (coll is DictionaryEntry)
            {
                DictionaryEntry e = (DictionaryEntry)coll;
                if (n == 0)
                    return e.Key;
                else if (n == 1)
                    return e.Value;
                throw new ArgumentOutOfRangeException("n");
            }
            
            if (coll.GetType().IsGenericType && coll.GetType().Name == "KeyValuePair`2")
            {
                if (n == 0)
                    return coll.GetType().InvokeMember("Key", BindingFlags.GetProperty, null, coll, null);
                else if (n == 1)
                    return coll.GetType().InvokeMember("Value", BindingFlags.GetProperty, null, coll, null);
                throw new ArgumentOutOfRangeException("n");
            }

            IMapEntry me = coll as IMapEntry;
            if (me != null)
            {
                if (n == 0)
                    return me.key();
                else if (n == 1)
                    return me.val();
                throw new ArgumentOutOfRangeException("n");
            }

            if (coll is Sequential)
            {
                ISeq seq = RT.seq(coll);
                coll = null;
                for (int i = 0; i <= n && seq != null; ++i, seq = seq.next())
                {
                    if (i == n)
                        return seq.first();
                }
                throw new ArgumentOutOfRangeException("n");
            }
            
            throw new InvalidOperationException("nth not supported on this type: " + Util.NameForType(coll.GetType()));
        }


        //static public Object nth(Object coll, long n, Object notFound)
        //{
        //    return nth(coll, (int)n, notFound);
        //}

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public Object nth(Object coll, int n, Object notFound)
        {
            Indexed v = coll as Indexed;

            if (v != null)
                return v.nth(n,notFound);

            return NthFrom(coll, n, notFound);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1502:AvoidExcessiveComplexity")]
        static object NthFrom(object coll, int n, object notFound)
        {
            if (coll == null)
                return notFound;
 
            if (n < 0)
                return notFound;

            String s = coll as String;

            if (s != null)
            {
                if (n < s.Length)
                    return s[n];
                return notFound;
            }

            if (coll.GetType().IsArray)
            {
                Array a = (Array)coll;
                if (n < a.Length)
                    return a.GetValue(n); 
                return notFound;
            }

            // Causes a problem with infinite LazySequences
            // Four years after the fact, I now know why the change was made in Java Rev 1218.
            // There is no RandomAccess equivalent in CLR.
            // So we don't blow off IList's completely, I put this after the code that catches LazySeqs.
            //IList list = coll as IList;
            //if (list != null)   // Changed to RandomAccess in Java Rev 1218.  
            //{
            //    if (n < list.Count)
            //        return list[n];
            //    return notFound;
            //}

            JReMatcher jrem = coll as JReMatcher;
            if (jrem != null)
            {
                if (jrem.IsUnrealizedOrFailed)
                    return notFound;
                if (n < jrem.groupCount())
                    return jrem.group(n);
                return notFound;
            }

            Match m = coll as Match;
            if ( m != null)
            {
                if (n < m.Groups.Count)
                    return m.Groups[n];
                return notFound;
            }
            
            
            if (coll is DictionaryEntry)
            {
                DictionaryEntry e = (DictionaryEntry)coll;
                if (n == 0)
                    return e.Key;
                else if (n == 1)
                    return e.Value;
                return notFound;
            }
            
            if (coll.GetType().IsGenericType && coll.GetType().Name == "KeyValuePair`2")
            {
                if (n == 0)
                    return coll.GetType().InvokeMember("Key", BindingFlags.GetProperty, null, coll, null);
                else if (n == 1)
                    return coll.GetType().InvokeMember("Value", BindingFlags.GetProperty, null, coll, null);
                return notFound;
            }

            IMapEntry me = coll as IMapEntry;
            if (me != null)
            {
                if (n == 0)
                    return me.key();
                else if (n == 1)
                    return me.val();
                return notFound;
            }

            if (coll is Sequential)
            {
                ISeq seq = RT.seq(coll);
                coll = null;  // release in case GC
                for (int i = 0; i <= n && seq != null; ++i, seq = seq.next())
                {
                    if (i == n)
                        return seq.first();
                }
                return notFound;
            }

            IList list = coll as IList;
            if (list != null)  
            {
                if (n < list.Count)
                    return list[n];
                return notFound;
            }

            throw new InvalidOperationException("nth not supported on this type: " + Util.NameForType(coll.GetType()));
        }

        #endregion

        #region boxing/casts

        #region box

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly", MessageId = "box")]
        static public Object box(Object x)
        {
            return x;
        }

        #endregion

        #region char casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(object x)
        {
            if (x is char)
                return (char)x;

            long n = longCast(x);  // Upstream: Util.ConvertToLong
            if (n < Char.MinValue || n > char.MaxValue)
                throw new ArgumentException("Value out of range for char: " + x);

            return (char)n;
        }

        // JVM version has the following, but they really seem to mess things up for me.

        //public static char charCast(byte x)
        //{
        //    char i = (char)x;
        //    if (i != x)
        //        throw new ArgumentException("Value out of range for char: " + x);
        //    return i;
        //}

        //public static char charCast(sbyte x)
        //{
        //    char i = (char)x;
        //    if (i != x)
        //        throw new ArgumentException("Value out of range for char: " + x);
        //    return i;
        //}

        //public static char charCast(short x)
        //{
        //    char i = (char)x;
        //    if (i != x)
        //        throw new ArgumentException("Value out of range for char: " + x);
        //    return i;
        //}

        //public static char charCast(ushort x)
        //{
        //    char i = (char)x;
        //    if (i != x)
        //        throw new ArgumentException("Value out of range for char: " + x);
        //    return i;
        //}

        //public static char charCast(int x)
        //{
        //    char i = (char)x;
        //    if (i != x)
        //        throw new ArgumentException("Value out of range for char: " + x);
        //    return i;
        //}

        //public static char charCast(uint x)
        //{
        //    char i = (char)x;
        //    if (i != x)
        //        throw new ArgumentException("Value out of range for char: " + x);
        //    return i;
        //}

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(long x)
        {
            char i = (char)x;
            if (i != x)
                throw new ArgumentException("Value out of range for char: " + x);
            return i;
        }

        //public static char charCast(ulong x)
        //{
        //    char i = (char)x;
        //    if (i != x)
        //        throw new ArgumentException("Value out of range for char: " + x);
        //    return i;
        //}

        //public static char charCast(float x)
        //{
        //    if (x >= Char.MinValue && x <= char.MaxValue)
        //        return (char)x;
        //    throw new ArgumentException("Value out of range for char: " + x);
        //}

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(double x)
        {
            if (x >= Char.MinValue && x <= char.MaxValue)
                return (char)x;
            throw new ArgumentException("Value out of range for char: " + x);
        }

        #endregion

        #region bool casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public bool booleanCast(object x)
        {
            if (x is Boolean)
                return ((Boolean)x);
            return x != null;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public bool booleanCast(bool x)
        {
            return x;
        }

        #endregion

        #region casting misc numeric types from object

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(object x)
        {
            if (x is byte)
                return (byte)x;

            long n = longCast(x);  // Upstream: Util.ConvertToLong
            if (n < Byte.MinValue || n > Byte.MaxValue)
                throw new ArgumentException("Value out of range for byte: " + x);

            return (byte)n; 
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(object x)
        {
            if (x is sbyte)
                return (sbyte)x;

            long n = longCast(x);  // Upstream: Util.ConvertToLong
            if (n < SByte.MinValue || n > SByte.MaxValue)
                throw new ArgumentException("Value out of range for byte: " + x);

            return (sbyte)n;
        }


        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(object x)
        {
            if (x is short)
                return (short)x;
            long n = longCast(x);  // Upstream: Util.ConvertToLong
            if (n < short.MinValue || n > short.MaxValue)
                throw new ArgumentException("Value out of range for short: " + x);

            return (short)n; 
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(object x)
        {
            if (x is ushort)
                return (ushort)x;
            long n = longCast(x);  // Upstream: Util.ConvertToLong
            if (n < ushort.MinValue || n > ushort.MaxValue)
                throw new ArgumentException("Value out of range for ushort: " + x);

            return (ushort)n;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(object x)
        {
            if (x is uint)
                return (uint)x;
            long n = longCast(x);  // Upstream: Util.ConvertToLong
            if (n < uint.MinValue || n > uint.MaxValue)
                throw new ArgumentException("Value out of range for uint: " + x);

            return (uint)n;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(object x)
        {
            // Upstream: Convert.ToUInt64(x), which rounds and throws OverflowException
            if (x is ulong u)
                return u;
            if (x is double || x is float)
                return ulongCast(Math.Truncate(Util.ConvertToDouble(x)));  // so -0.5 gives 0, as longCast does
            if (x is decimal d)
            {
                d = decimal.Truncate(d);
                if (d < UInt64.MinValue || d > UInt64.MaxValue)
                    throw new ArgumentException("Value out of range for ulong: " + x);
                return (ulong)d;
            }
            BigInt bi = x as BigInt;
            if (bi != null)
                return bi.Bipart == null ? ulongCast(bi.Lpart) : ulongCast(bi.Bipart, x);
            BigInteger big = x as BigInteger;
            if (big != null)
                return ulongCast(big, x);
            Ratio r = x as Ratio;
            if (r != null)
                return ulongCast(r.BigIntegerValue(), x);
            BigDecimal bd = x as BigDecimal;
            if (bd != null)
                return ulongCast(bd.ToBigInteger(), x);
            return ulongCast(longCast(x));
        }

        static ulong ulongCast(BigInteger big, object x)
        {
            ulong n;
            if (big.AsUInt64(out n))
                return n;
            throw new ArgumentException("Value out of range for ulong: " + x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static decimal decimalCast(object x)
        {
            return Convert.ToDecimal(x);
        }

        #endregion

        #region casting misc numeric types from primitives

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(char x)
        {
            if (x > (ulong)Byte.MaxValue)
                throw new ArgumentException("Value out of range for byte: " + x);

            return (byte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(byte x)
        {
            return (byte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(sbyte x)
        {
            if (x < 0 || x > Byte.MaxValue)
                throw new ArgumentException("Value out of range for byte: " + x);

            return (byte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(short x)
        {
            if (x < 0 || x > Byte.MaxValue)
                throw new ArgumentException("Value out of range for byte: " + x);

            return (byte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(ushort x)
        {
            if (x > (ulong)Byte.MaxValue)
                throw new ArgumentException("Value out of range for byte: " + x);

            return (byte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(int x)
        {
            if (x < 0 || x > Byte.MaxValue)
                throw new ArgumentException("Value out of range for byte: " + x);

            return (byte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(uint x)
        {
            if (x > (ulong)Byte.MaxValue)
                throw new ArgumentException("Value out of range for byte: " + x);

            return (byte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(long x)
        {
            if (x < 0 || x > Byte.MaxValue)
                throw new ArgumentException("Value out of range for byte: " + x);

            return (byte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(ulong x)
        {
            if (x > (ulong)Byte.MaxValue)
                throw new ArgumentException("Value out of range for byte: " + x);

            return (byte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(float x)  // Upstream has none; the JVM's has this check
        {
            if (x >= Byte.MinValue && x <= Byte.MaxValue)
                return (byte)x;
            throw new ArgumentException("Value out of range for byte: " + x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte byteCast(double x)  // Upstream has none; the JVM's has this check
        {
            if (x >= Byte.MinValue && x <= Byte.MaxValue)
                return (byte)x;
            throw new ArgumentException("Value out of range for byte: " + x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(char x)
        {
            if (x > (ulong)SByte.MaxValue)
                throw new ArgumentException("Value out of range for sbyte: " + x);

            return (sbyte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(byte x)
        {
            if (x > (ulong)SByte.MaxValue)
                throw new ArgumentException("Value out of range for sbyte: " + x);

            return (sbyte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(sbyte x)
        {
            return (sbyte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(short x)
        {
            if (x < SByte.MinValue || x > SByte.MaxValue)
                throw new ArgumentException("Value out of range for sbyte: " + x);

            return (sbyte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(ushort x)
        {
            if (x > (ulong)SByte.MaxValue)
                throw new ArgumentException("Value out of range for sbyte: " + x);

            return (sbyte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(int x)
        {
            if (x < SByte.MinValue || x > SByte.MaxValue)
                throw new ArgumentException("Value out of range for sbyte: " + x);

            return (sbyte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(uint x)
        {
            if (x > (ulong)SByte.MaxValue)
                throw new ArgumentException("Value out of range for sbyte: " + x);

            return (sbyte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(long x)
        {
            if (x < SByte.MinValue || x > SByte.MaxValue)
                throw new ArgumentException("Value out of range for sbyte: " + x);

            return (sbyte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(ulong x)
        {
            if (x > (ulong)SByte.MaxValue)
                throw new ArgumentException("Value out of range for sbyte: " + x);

            return (sbyte)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(float x)  // Upstream has none
        {
            if (x >= SByte.MinValue && x <= SByte.MaxValue)
                return (sbyte)x;
            throw new ArgumentException("Value out of range for sbyte: " + x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte sbyteCast(double x)  // Upstream has none
        {
            if (x >= SByte.MinValue && x <= SByte.MaxValue)
                return (sbyte)x;
            throw new ArgumentException("Value out of range for sbyte: " + x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(char x)
        {
            if (x > (ulong)Int16.MaxValue)
                throw new ArgumentException("Value out of range for short: " + x);

            return (short)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(byte x)
        {
            return (short)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(sbyte x)
        {
            return (short)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(short x)
        {
            return (short)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(ushort x)
        {
            if (x > (ulong)Int16.MaxValue)
                throw new ArgumentException("Value out of range for short: " + x);

            return (short)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(int x)
        {
            if (x < Int16.MinValue || x > Int16.MaxValue)
                throw new ArgumentException("Value out of range for short: " + x);

            return (short)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(uint x)
        {
            if (x > (ulong)Int16.MaxValue)
                throw new ArgumentException("Value out of range for short: " + x);

            return (short)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(long x)
        {
            if (x < Int16.MinValue || x > Int16.MaxValue)
                throw new ArgumentException("Value out of range for short: " + x);

            return (short)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(ulong x)
        {
            if (x > (ulong)Int16.MaxValue)
                throw new ArgumentException("Value out of range for short: " + x);

            return (short)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(float x)  // Upstream has none; the JVM's has this check
        {
            if (x >= Int16.MinValue && x <= Int16.MaxValue)
                return (short)x;
            throw new ArgumentException("Value out of range for short: " + x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short shortCast(double x)  // Upstream has none; the JVM's has this check
        {
            if (x >= Int16.MinValue && x <= Int16.MaxValue)
                return (short)x;
            throw new ArgumentException("Value out of range for short: " + x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(char x)
        {
            return (ushort)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(byte x)
        {
            return (ushort)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(sbyte x)
        {
            if (x < 0 || x > UInt16.MaxValue)
                throw new ArgumentException("Value out of range for ushort: " + x);

            return (ushort)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(short x)
        {
            if (x < 0 || x > UInt16.MaxValue)
                throw new ArgumentException("Value out of range for ushort: " + x);

            return (ushort)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(ushort x)
        {
            return (ushort)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(int x)
        {
            if (x < 0 || x > UInt16.MaxValue)
                throw new ArgumentException("Value out of range for ushort: " + x);

            return (ushort)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(uint x)
        {
            if (x > (ulong)UInt16.MaxValue)
                throw new ArgumentException("Value out of range for ushort: " + x);

            return (ushort)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(long x)
        {
            if (x < 0 || x > UInt16.MaxValue)
                throw new ArgumentException("Value out of range for ushort: " + x);

            return (ushort)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(ulong x)
        {
            if (x > (ulong)UInt16.MaxValue)
                throw new ArgumentException("Value out of range for ushort: " + x);

            return (ushort)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(float x)  // Upstream has none
        {
            if (x >= UInt16.MinValue && x <= UInt16.MaxValue)
                return (ushort)x;
            throw new ArgumentException("Value out of range for ushort: " + x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort ushortCast(double x)  // Upstream has none
        {
            if (x >= UInt16.MinValue && x <= UInt16.MaxValue)
                return (ushort)x;
            throw new ArgumentException("Value out of range for ushort: " + x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(char x)
        {
            return (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(byte x)
        {
            return (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(sbyte x)
        {
            if (x < 0 || x > UInt32.MaxValue)
                throw new ArgumentException("Value out of range for uint: " + x);

            return (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(short x)
        {
            if (x < 0 || x > UInt32.MaxValue)
                throw new ArgumentException("Value out of range for uint: " + x);

            return (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(ushort x)
        {
            return (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(int x)
        {
            if (x < 0 || x > UInt32.MaxValue)
                throw new ArgumentException("Value out of range for uint: " + x);

            return (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(uint x)
        {
            return (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(long x)
        {
            if (x < 0 || x > UInt32.MaxValue)
                throw new ArgumentException("Value out of range for uint: " + x);

            return (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(ulong x)
        {
            if (x > (ulong)UInt32.MaxValue)
                throw new ArgumentException("Value out of range for uint: " + x);

            return (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(float x)  // Upstream has none
        {
            if (x < UInt32.MinValue || x > UInt32.MaxValue)
                throw new ArgumentException("Value out of range for uint: " + x);

            return float.IsNaN(x) ? 0 : (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint uintCast(double x)  // Upstream has none
        {
            if (x < UInt32.MinValue || x > UInt32.MaxValue)
                throw new ArgumentException("Value out of range for uint: " + x);

            return Double.IsNaN(x) ? 0 : (uint)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(char x)
        {
            return (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(byte x)
        {
            return (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(sbyte x)
        {
            if (x < 0)
                throw new ArgumentException("Value out of range for ulong: " + x);

            return (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(short x)
        {
            if (x < 0)
                throw new ArgumentException("Value out of range for ulong: " + x);

            return (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(ushort x)
        {
            return (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(int x)
        {
            if (x < 0)
                throw new ArgumentException("Value out of range for ulong: " + x);

            return (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(uint x)
        {
            return (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(long x)
        {
            if (x < 0)
                throw new ArgumentException("Value out of range for ulong: " + x);

            return (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(ulong x)
        {
            return (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(float x)  // Upstream has none
        {
            if (x < UInt64.MinValue || x > UInt64.MaxValue)
                throw new ArgumentException("Value out of range for ulong: " + x);

            return float.IsNaN(x) ? 0 : (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong ulongCast(double x)  // Upstream has none
        {
            if (x < UInt64.MinValue || x > UInt64.MaxValue)
                throw new ArgumentException("Value out of range for ulong: " + x);

            return Double.IsNaN(x) ? 0 : (ulong)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(char x)
        {
            return (char)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(byte x)
        {
            return (char)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(sbyte x)
        {
            if (x < 0 || x > Char.MaxValue)
                throw new ArgumentException("Value out of range for char: " + x);

            return (char)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(short x)
        {
            if (x < 0 || x > Char.MaxValue)
                throw new ArgumentException("Value out of range for char: " + x);

            return (char)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(ushort x)
        {
            return (char)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(int x)
        {
            if (x < 0 || x > Char.MaxValue)
                throw new ArgumentException("Value out of range for char: " + x);

            return (char)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(uint x)
        {
            if (x > (ulong)Char.MaxValue)
                throw new ArgumentException("Value out of range for char: " + x);

            return (char)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(ulong x)
        {
            if (x > (ulong)Char.MaxValue)
                throw new ArgumentException("Value out of range for char: " + x);

            return (char)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char charCast(float x)  // Upstream has none; the JVM's has this check
        {
            if (x >= Char.MinValue && x <= Char.MaxValue)
                return (char)x;
            throw new ArgumentException("Value out of range for char: " + x);
        }

        #endregion

        #region int casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static int intCast(object x)
        {
            if (x is int)
                return (int)x;
            return intCast(longCast(x));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(char x)
        {
            return x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(byte x)
        {
            return x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(sbyte x)
        {
            return x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(short x)
        {
            return x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(ushort x)
        {
            return x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(int x)
        {
            return x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(uint x)
        {
            if (x > int.MaxValue)
                throw new ArgumentException("Value out of range for int: " + x);

            return (int)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(float x)
        {
            if (x < int.MinValue || x > int.MaxValue)
                throw new ArgumentException("Value out of range for int: " + x);

            return float.IsNaN(x) ? 0 : (int)x;  // Upstream: (int)x
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(long x)
        {
            int i = (int)x;

            if ( i != x )
                throw new ArgumentException("Value out of range for int: " + x);

            return i;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(ulong x)
        {
            if ( x > int.MaxValue)
                throw new ArgumentException("Value out of range for int: " + x);

            return (int)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int intCast(double x)
        {
            if (x < int.MinValue || x > int.MaxValue)
                throw new ArgumentException("Value out of range for int: " + x);

            return Double.IsNaN(x) ? 0 : (int)x;  // Upstream: (int)x
        }

        #endregion

        #region long casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long longCast(object x)
        {
            if (x is long)
                return (long)x;

            if (x is int)
                return (long)(int)x;

            BigInt bi = x as BigInt;
            if (bi != null)
            {
                if (bi.Bipart == null)
                    return bi.Lpart;
                else
                    throw new ArgumentException("Value out of range for long: " + x);
            }

            BigInteger big = x as BigInteger;
            if (big != null)
            {
                long n;
                if (big.AsInt64(out n))
                    return n;
                else
                    throw new ArgumentException("Value out of range for long: " + x);
            }
            
            if (x is ulong)
            {
                ulong ux = (ulong)x;
                if (ux > long.MaxValue)
                    throw new ArgumentException("Value out of range for long: " + x);
                return (long)ux;
            }
            
            if (x is byte || x is short || x is uint || x is sbyte || x is ushort)
                return Util.ConvertToLong(x);


            Ratio r = x as Ratio;
            if (r != null)
                return longCast(r.BigIntegerValue());

            if (x is Char)
                return longCast((char)x);

            if (x is decimal d)  // Upstream: through a double, which rounds
            {
                d = decimal.Truncate(d);
                if (d < long.MinValue || d > long.MaxValue)
                    throw new ArgumentException("Value out of range for long: " + x);
                return (long)d;
            }

            return longCast(Util.ConvertToDouble(x));
        }


        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long longCast(char x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long longCast(byte x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long longCast(sbyte x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long longCast(short x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long longCast(ushort x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long longCast(uint x) { return x; }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long longCast(int x) { return x; }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long longCast(float x)
        {
            if ( x < long.MinValue || x > long.MaxValue )
                throw new ArgumentException("Value out of range for long: " + x);
            
            return float.IsNaN(x) ? 0 : (long)x;  // Upstream: (long)x
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long longCast(long x)
        {
            return x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long longCast(ulong x)
        {
            if (x > long.MaxValue)
                throw new ArgumentException("Value out of range for long: " + x);

            return (long)x;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long longCast(double x)
        {
            if (x < long.MinValue || x > long.MaxValue)
                throw new ArgumentException("Value out of range for long: " + x);

            return Double.IsNaN(x) ? 0 : (long)x;  // Upstream: (long)x
        }

        #endregion

        #region float casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(object x)
        {
            if (x is float)
                return (float)x;

            double n = Util.ConvertToDouble(x);
            if (n < float.MinValue || n > float.MaxValue)
                throw new ArgumentException("Value out of range for float: " + x);

            return (float)n;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(char x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(byte x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(sbyte x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(short x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(ushort x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(int x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(uint x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(long x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(ulong x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(float x) { return x; }


        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(decimal x)
        {
            return floatCast((double)x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float floatCast(double x)
        {
            if (x < float.MinValue || x > float.MaxValue)
                throw new ArgumentException("Valueout of range for float: " + x);
            return (float)x;
        }

        #endregion

        #region double casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(object x)
        {
            return Util.ConvertToDouble(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(char x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(byte x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(sbyte x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(short x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(ushort x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(int x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(uint x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(long x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(ulong x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(float x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(double x) { return x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double doubleCast(decimal x) { return (double)x; }

        #endregion

        #region unchecked byte casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(Object x)
        {
            return Util.ConvertToByte(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(char x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(byte x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(sbyte x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(short x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(ushort x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(int x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(uint x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(long x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(ulong x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(float x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(double x) { return (byte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public byte uncheckedByteCast(decimal x) { return (byte)x; }

        #endregion

        #region unchecked sbyte casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(Object x)
        {
            return Util.ConvertToSByte(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(char x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(byte x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(sbyte x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(short x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(ushort x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(int x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(uint x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(long x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(ulong x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(float x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(double x) { return (sbyte)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public sbyte uncheckedSByteCast(decimal x) { return (sbyte)x; }

        #endregion

        #region unchecked short casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(Object x)
        {
            return Util.ConvertToShort(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(char x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(byte x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(sbyte x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(short x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(ushort x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(int x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(uint x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(long x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(ulong x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(float x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(double x) { return (short)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public short uncheckedShortCast(decimal x) { return (short)x; }

        #endregion

        #region unchecked ushort casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(Object x)
        {
            return Util.ConvertToUShort(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(char x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(byte x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(sbyte x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(short x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(ushort x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(int x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(uint x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(long x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(ulong x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(float x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(double x) { return (ushort)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ushort uncheckedUShortCast(decimal x) { return (ushort)x; }

        #endregion

        #region unchecked int casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(Object x)
        {
            return Util.ConvertToInt(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(char x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(byte x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(sbyte x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(short x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(ushort x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(int x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(uint x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(long x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(ulong x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(float x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(double x) { return (int)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public int uncheckedIntCast(decimal x) { return (int)x; }

        #endregion

        #region unchecked uint casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(Object x)
        {
            return Util.ConvertToUInt(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(char x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(byte x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(sbyte x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(short x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(ushort x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(int x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(uint x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(long x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(ulong x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(float x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(double x) { return (uint)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public uint uncheckedUIntCast(decimal x) { return (uint)x; }

        #endregion
        
        #region unchecked long casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(Object x)
        {
            return Util.ConvertToLong(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(char x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(byte x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(sbyte x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(short x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(ushort x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(int x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(uint x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(long x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(ulong x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(float x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(double x) { return (long)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public long uncheckedLongCast(decimal x) { return (long)x; }

        #endregion

        #region unchecked ulong casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(Object x)
        {
            return Util.ConvertToULong(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(char x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(byte x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(sbyte x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(short x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(ushort x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(int x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(uint x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(long x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(ulong x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(float x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(double x) { return (ulong)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public ulong uncheckedULongCast(decimal x) { return (ulong)x; }

        #endregion

        #region unchecked float casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(Object x)
        {
            return Util.ConvertToFloat(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(char x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(byte x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(sbyte x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(short x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(ushort x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(int x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(uint x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(long x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(ulong x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(float x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(double x) { return (float)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public float uncheckedFloatCast(decimal x) { return (float)x; }

        #endregion

        #region unchecked double casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(Object x)
        {
            return Util.ConvertToDouble(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(char x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(byte x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(sbyte x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(short x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(ushort x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(int x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(uint x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(long x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(ulong x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(float x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(double x) { return (double)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public double uncheckedDoubleCast(decimal x) { return (double)x; }

        #endregion

        #region unchecked decimal casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(Object x)
        {
            return Util.ConvertToDecimal(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(char x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(byte x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(sbyte x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(short x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(ushort x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(int x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(uint x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(long x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(ulong x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(float x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(double x) { return (decimal)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public decimal uncheckedDecimalCast(decimal x) { return (decimal)x; }

        #endregion

        #region unchecked char casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(Object x)
        {
            if (x is char)
                return (char)x;
            return (char)Util.ConvertToLong(x);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(char x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(byte x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(sbyte x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(short x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(ushort x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(int x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(uint x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(long x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(ulong x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(float x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(double x) { return (char)x; }
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public char uncheckedCharCast(decimal x) { return (char)x; }

        #endregion

        #region IntPtr casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public IntPtr intPtrCast(object x)
        {
            if(x is IntPtr)
                return (IntPtr) x;
            return IntPtr.Zero;
        }
        #endregion

        #region UIntPtr casting

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public UIntPtr uintPtrCast(object x)
        {
            if(x is UIntPtr)
                return (UIntPtr) x;
            return UIntPtr.Zero;
        }
        #endregion

        #endregion

        #region  More collection support

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static IPersistentMap map(params object[] init)
        {
            if (init == null)
                return PersistentArrayMap.EMPTY;
            else if (init.Length <= PersistentArrayMap.HashtableThreshold)
                return PersistentArrayMap.createWithCheck(init);
            else 
                return PersistentHashMap.createWithCheck(init);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static IPersistentMap mapUniqueKeys(params object[] init)
        {
            if (init == null)
                return PersistentArrayMap.EMPTY;
            else if (init.Length <= PersistentArrayMap.HashtableThreshold)
                return new PersistentArrayMap(init);
            return PersistentHashMap.create(init);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static IPersistentSet set(params object[] init)
        {
            return PersistentHashSet.createWithCheck(init);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static IPersistentVector vector(params object[] init)
        {
            return LazilyPersistentVector.createOwning(init);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static IPersistentVector subvec(IPersistentVector v, int start, int end)
        {
            if ( start < 0 )
                throw new ArgumentOutOfRangeException("start","cannot be less than zero");

            if (end < start )
                throw new ArgumentOutOfRangeException("end","cannot be less than start");

            if ( end > v.count())
                throw new ArgumentOutOfRangeException("end","cannot be past the end of the vector");

            if (start == end)
                return PersistentVector.EMPTY;
            return new APersistentVector.SubVector(null, v, start, end);
        }


        #endregion

        #region List support

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq list()
        {
            return null;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq list(object arg1)
        {
            return new PersistentList(arg1);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq list(object arg1, object arg2)
        {
            return listStar(arg1, arg2, null);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq list(object arg1, object arg2, object arg3)
        {
            return listStar(arg1, arg2, arg3, null);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq list(object arg1, object arg2, object arg3, object arg4)
        {
            return listStar(arg1, arg2, arg3, arg4, null);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq list(object arg1, object arg2, object arg3, object arg4, object arg5)
        {
            return listStar(arg1, arg2, arg3, arg4, arg5, null);
        }



        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq listStar(object arg1, ISeq rest)
        {
            return cons(arg1, rest);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq listStar(object arg1, object arg2, ISeq rest)
        {
            return cons(arg1, cons(arg2, rest));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq listStar(object arg1, object arg2, object arg3, ISeq rest)
        {
            return cons(arg1, cons(arg2, cons(arg3, rest)));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq listStar(object arg1, object arg2, object arg3, object arg4, ISeq rest)
        {
            return cons(arg1, cons(arg2, cons(arg3, cons(arg4, rest))));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq listStar(object arg1, object arg2, object arg3, object arg4, object arg5, ISeq rest)
        {
            return cons(arg1, cons(arg2, cons(arg3, cons(arg4, cons(arg5, rest)))));
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ISeq arrayToList(object[] items)
        {
            ISeq ret = null;
            for (int i = items.Length - 1; i >= 0; --i)
                ret = (ISeq)cons(items[i], ret);
            return ret;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1707:IdentifiersShouldNotContainUnderscores")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static Object[] object_array(Object sizeOrSeq)
        {
            if (Util.IsNumeric(sizeOrSeq))
                return new Object[Util.ConvertToInt(sizeOrSeq)];
            else
            {
                ISeq s = RT.seq(sizeOrSeq);
                int size = RT.count(s);
                Object[] ret = new Object[size];
                for (int i = 0; i < size && s != null; i++, s = s.next())
                    ret[i] = s.first();
                return ret;
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object[] toArray(object coll)
        {
            if (coll == null)
                return EmptyObjectArray;

            object[] objArray = coll as object[];
            if (objArray != null)
                return objArray;

            // In CLR, ICollection does not have a toArray.  
            // ICollection derives from IEnumerable, so the IEnumerable clause will take care of it.
            //if (coll instanceof Collection)
            //  return ((Collection)coll).toArray();
            //  TODO: List has a toArray -- generic -- need type. 

            IEnumerable ie = coll as IEnumerable;
            if (ie != null)
                return IEnumToArray(ie);

            // Java has Map here, but IDictionary is IEnumerable, so it will be handled by previous clause.

            String s = coll as string;
            if (s != null)
            {
                char[] chars = s.ToCharArray();
                // TODO: Determine if we need to make a copy (Java version does, not sure if CLR requires it)
                object[] ret = new object[chars.Length];
                for (int i = 0; i < chars.Length; i++)
                    ret[i] = chars[i];
                return ret;
            }

            // This used to be in the java version.  No longer.  Do we need?
            //else if (coll is ISeq)
            //    return toArray((ISeq)coll);
            //else if (coll is IPersistentCollection)
            //    return toArray(((IPersistentCollection)coll).seq());
            
            if (coll.GetType().IsArray)
            {
                ISeq iseq = (seq(coll));
                object[] ret = new object[count(iseq)];
                for (int i = 0; i < ret.Length; i++, iseq = iseq.next())
                    ret[i] = iseq.first();
                return ret;
            }
            
            throw new InvalidOperationException("Unable to convert: " + coll.GetType() + " to Object[]");
        }

        private static object[] IEnumToArray(IEnumerable e)
        {
            List<object> list = new List<object>();
            foreach (object o in e)
                list.Add(o);

            return list.ToArray();
        }

        //private static object[] toArray(ISeq seq)
        //{
        //    object[] array = new object[seq.count()];
        //    int i = 0;
        //    for (ISeq s = seq; s != null; s = s.rest(), i++)
        //        array[i] = s.first();
        //    return array;
        //}

        public static T[] SeqToArray<T>(ISeq x)
        {
            if (x == null)
                return new T[0];

            T[] array = new T[RT.Length(x)];
            int i = 0;
            for (ISeq s = x; s != null; s = s.next(), i++)
                array[i] = (T)s.first();
            return array;
        }


        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public object seqToTypedArray(ISeq seq)
        {
            Type type = (seq != null && seq.first() != null) ? seq.first().GetType() : typeof(Object);
            return seqToTypedArray(type, seq);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public object seqToTypedArray(Type type, ISeq seq)
        {
            Array ret = Array.CreateInstance(type, Length(seq));
            if (type == typeof(int))
                for (int i = 0; seq != null; ++i, seq = seq.next())
                    ret.SetValue(intCast(seq.first()), i);
            else if (type == typeof(byte))
                for (int i = 0; seq != null; ++i, seq = seq.next())
                    ret.SetValue(byteCast(seq.first()), i);
            else if (type == typeof(float))
                for (int i = 0; seq != null; ++i, seq = seq.next())
                    ret.SetValue(floatCast(seq.first()), i);
            else if (type == typeof(short))
                for (int i = 0; seq != null; ++i, seq = seq.next())
                    ret.SetValue(shortCast(seq.first()), i);
            else if (type == typeof(char))
                for (int i = 0; seq != null; ++i, seq = seq.next())
                    ret.SetValue(charCast(seq.first()), i);
            else if (type == typeof(sbyte))
                for (int i = 0; seq != null; ++i, seq = seq.next())
                    ret.SetValue(sbyteCast(seq.first()), i);
            else if (type == typeof(uint))
                for (int i = 0; seq != null; ++i, seq = seq.next())
                    ret.SetValue(uintCast(seq.first()), i);
            else if (type == typeof(ushort))
                for (int i = 0; seq != null; ++i, seq = seq.next())
                    ret.SetValue(ushortCast(seq.first()), i);
            else if (type == typeof(ulong))
                for (int i = 0; seq != null; ++i, seq = seq.next())
                    ret.SetValue(ulongCast(seq.first()), i);
            else
                for (int i = 0; seq != null; ++i, seq = seq.next())
                    ret.SetValue(seq.first(), i);
            return ret;
        }

        static public int Length(ISeq list)
        {
            int i = 0;
            for (ISeq c = list; c != null; c = c.next())
                i++;
            return i;
        }

        public static int BoundedLength(ISeq list, int limit)
        {
            int i = 0;
            for (ISeq c = list; c != null && i <= limit; c = c.next())
            {
                i++;
            }
            return i;
        }

        #endregion

        #region Reader support

        static bool ReadTrueFalseDefault(string s, bool def)
        {
            if ("true".Equals(s))
                return true;
            else if ("false".Equals(s))
                return false;
            return def;
        }

        static Object ReadTrueFalseUnknown(String s)
        {
            if (s.Equals("true"))
                return true;
            else if (s.Equals("false"))
                return false;
            return Keyword.intern(null, "unknown");
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static bool isReduced(Object r)
        {
            return r is Reduced;
        }
        
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static bool suppressRead()
        {
            return booleanCast(SuppressReadVar.deref());
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public string printString(object x)
        {
            using (StringWriter sw = new StringWriter())
            {
                print(x, sw);
                return sw.ToString();
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public Object readString(String s)
        {
            return readString(s,null);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        static public Object readString(String s, Object opts)
        {
            using (PushbackTextReader r = new PushbackTextReader(new StringReader(s)))
                return LispReader.read(r, opts);
        }


        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Maintainability", "CA1502:AvoidExcessiveComplexity"), System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1800:DoNotCastUnnecessarily")]
        static public void print(Object x, TextWriter w)
        {
            //call multimethod
            if (PrintInitializedVar.isBound && RT.booleanCast(PrintInitializedVar.deref()))
            {
                PrOnVar.invoke(x, w);
                return;
            }

            bool readably = booleanCast(PrintReadablyVar.deref());

            // Print meta, if exists & should be printed
            if (x is Obj)
            {
                Obj o = x as Obj;
                if (RT.count(o.meta()) > 0 && 
                     ((readably && booleanCast(PrintMetaVar.deref()))
                    || booleanCast(PrintDupVar.deref())))
                {
                    IPersistentMap meta = o.meta();
                    w.Write("#^");
                    if (meta.count() == 1 && meta.containsKey(TagKey))
                        print(meta.valAt(TagKey), w);
                    else
                        print(meta, w);
                    w.Write(' ');
                }
            }

            if (x == null)
                w.Write("nil");
            else if (x is ISeq || x is IPersistentList)
            {
                w.Write('(');
                printInnerSeq(seq(x), w);
                w.Write(')');
            }
            else if (x is string)
            {
                string s = x as string;
                if (!readably)
                    w.Write(s);
                else
                {
                    w.Write('"');
                    foreach (char c in s)
                    {
                        switch (c)
                        {
                            case '\n':
                                w.Write("\\n");
                                break;
                            case '\t':
                                w.Write("\\t");
                                break;
                            case '\r':
                                w.Write("\\r");
                                break;
                            case '"':
                                w.Write("\\\"");
                                break;
                            case '\\':
                                w.Write("\\\\");
                                break;
                            case '\f':
                                w.Write("\\f");
                                break;
                            case '\b':
                                w.Write("\\b");
                                break;
                            default:
                                w.Write(c);
                                break;
                        }
                    }
                    w.Write('"');
                }
            }
            else if (x is IPersistentMap)
            {
                w.Write('{');
                for (ISeq s = seq(x); s != null; s = s.next())
                {
                    IMapEntry e = (IMapEntry)s.first();
                    print(e.key(), w);
                    w.Write(' ');
                    print(e.val(), w);
                    if (s.next() != null)
                        w.Write(", ");
                }
                w.Write('}');
            }
            else if (x is IPersistentVector)
            {
                IPersistentVector v = x as IPersistentVector;
                int n = v.count();
                w.Write('[');
                for (int i = 0; i < n; i++)
                {
                    print(v.nth(i), w);
                    if (i < n - 1)
                        w.Write(" ");
                }
                w.Write(']');
            }
            else if (x is IPersistentSet)
            {
                w.Write("#{");
                for (ISeq s = seq(x); s != null; s = s.next())
                {
                    print(s.first(), w);
                    if (s.next() != null)
                        w.Write(" ");
                }
                w.Write('}');
            }
            else if (x is Char)
            {
                char c = (char)x;
                if (!readably)
                    w.Write(c);
                else
                {
                    w.Write('\\');
                    switch (c)
                    {
                        case '\n':
                            w.Write("newline");
                            break;
                        case '\t':
                            w.Write("tab");
                            break;
                        case ' ':
                            w.Write("space");
                            break;
                        case '\b':
                            w.Write("backspace");
                            break;
                        case '\f':
                            w.Write("formfeed");
                            break;
                        case '\r':
                            w.Write("return");
                            break;
                        default:
                            w.Write(c);
                            break;
                    }
                }
            }
            else if (x is Type)
            {
                string tName = ((Type)x).AssemblyQualifiedName;
                if (LispReader.NameRequiresEscaping(tName))
                    tName = LispReader.VbarEscape(tName);
                w.Write("#=");
                w.Write(tName);
            }
            else if (x is BigDecimal && readably)
            {
                w.Write(x.ToString());
                w.Write("M");
            }
            else if (x is BigInt && readably)
            {
                w.Write(x.ToString());
                w.Write("N");
            }
            else if (x is BigInteger && readably)
            {
                w.Write(x.ToString());
                w.Write("BIGINT");
            }
            else if (x is Var)
            {
                Var v = x as Var;
                w.Write("#=(var {0}/{1})", v.Namespace.Name, v.Symbol);
            }
            else if (x is Regex)
            {
                Regex r = (Regex)x;
                w.Write("#\"{0}\"", r.ToString());
            }
            //else
            //    w.Write(x.ToString());
            // The clause above is what Java has, and would have been nice.
            // Doesn't work for me, for one reason:  
            // When generating initializations for static variables in the classes representing IFns,
            //    let's say the value is the double 7.0.
            //    we generate code that says   (double)RT.readFromString("7")
            //    so we get a boxed int, which CLR won't cast to double.  Sigh.
            //    So I need double/float to print a trailing .0 even when integer-valued.
            else if (x is double || x is float)
            {
                string s = x.ToString();
                if (!s.Contains('.') && !s.Contains('E'))
                    s = s + ".0";
                w.Write(s);
            }
            else
                w.Write(x.ToString());
        }


        private static void printInnerSeq(ISeq x, TextWriter w)
        {
            for (ISeq s = x; s != null; s = s.next())
            {
                print(s.first(), w);
                if (s.next() != null)
                    w.Write(' ');
            }
        }

        public static string PrintToConsole(object x)
        {
            string ret = printString(x);
            Console.WriteLine(ret);
            return ret;
        }



        #endregion

        #region Locating types


        class CaseInsensitiveAssemblyNameComparer : IEqualityComparer<AssemblyName>
        {
            public bool Equals(AssemblyName x, AssemblyName y)
            {
                return string.Equals(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);
            }

            public int GetHashCode(AssemblyName obj)
            {
                return obj.Name.ToLowerInvariant().GetHashCode();
            }
        }


        // Cache for all runtime library assembly names, loaded once on demand.
        // Key is the assembly name.  Value is either the path or empty string.
        // If non-empty can use Assembly.LoadFrom(path) to load.
        // If empty, must use Assembly.Load(name).


        private static readonly Lazy<Dictionary<AssemblyName, string>> _runtimeAssemblyNames = new(() =>
        {
            Dictionary<AssemblyName, string> names = new(new CaseInsensitiveAssemblyNameComparer());

#if !NETFRAMEWORK
            try
            {
                // DependencyContext.Default can be null in some scenarios (like unit tests or static initializers).
                // Loading the context from a known assembly is more robust.
                var entryAssembly = Assembly.GetEntryAssembly() ?? typeof(RT).Assembly;
                var context = Microsoft.Extensions.DependencyModel.DependencyContext.Load(entryAssembly);
                if (context != null)
                {
                    foreach (var lib in context.RuntimeLibraries)
                    {
                        foreach (var assembly in lib.RuntimeAssemblyGroups.SelectMany(g => g.AssetPaths))
                        {
                            try
                            {
                                var asmName = new AssemblyName(Path.GetFileNameWithoutExtension(assembly));

                                // Resolve to actual file path so Assembly.LoadFrom works later.
                                // Published apps copy all dependency DLLs to the base directory.
                                var fullPath = Path.Combine(AppContext.BaseDirectory, Path.GetFileName(assembly));
                                if (File.Exists(fullPath))
                                    names[asmName] = fullPath;
                                else if (!names.ContainsKey(asmName))
                                    names[asmName] = string.Empty;  // fallback: Assembly.Load will be tried
                            }
                            catch { }
                        }
                    }
                }
            }
            catch { }
#endif


#if (NET48_OR_GREATER || !NETFRAMEWORK)
            var trustedAssemblies = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
#else
            var trustedAssemblies = "";
#endif
            if (!string.IsNullOrEmpty(trustedAssemblies))
            {
                var paths = trustedAssemblies.Split(Path.PathSeparator);

                foreach (var path in paths)
                {
                    names[new AssemblyName(Path.GetFileNameWithoutExtension(path))] = path;
                }
            }

            return names;
        });

        internal static readonly char[] _triggerTypeChars = ['`', ',', '[', '&', '*'];

        public static Type classForName(string p)
        {
            return classForName(p, CurrentNSVar.deref() as Namespace, true);
        }

        // Leaving in this metering code for now.
        // Remove after we're done debugging.

        public static int NumDuplicates { get; set; } = 0;
        public static int NumDirects { get; set; } = 0;
        public static int NumLoadedAssemblyFinds { get; set; } = 0;
        public static int NumRuntimeAssemblyLoads { get; set; } = 0;
        public static int NumRuntimeAssemblyFinds { get; set; } = 0;
        public static int NumParsing { get; set; } = 0;
        public static int NumFails { get; set; } = 0;

        public static void ClassForNameReport()
        {
            Console.WriteLine($"NumDuplicates:           {NumDuplicates}");
            Console.WriteLine($"NumDirects:              {NumDirects}");
            Console.WriteLine($"NumLoadedAssemblyFinds:  {NumLoadedAssemblyFinds}");
            Console.WriteLine($"NumRuntimeAssemblyLoads: {NumRuntimeAssemblyLoads}");
            Console.WriteLine($"NumRuntimeAssemblyFinds: {NumRuntimeAssemblyFinds}");
            Console.WriteLine($"NumParsing:              {NumParsing}");
            Console.WriteLine($"NumFails:                {NumFails}");
        }

        internal static Type classForName(string p, Namespace ns, bool canCallClrTypeSpec)
        {
            // First, check for types generated during the current compilation session.

            Type t = Compiler.FindDuplicateType(p);
            if (t != null)
            {
                NumDuplicates++;
                return t;
            }

            // Try using Type.GetType which can find types with assembly-qualified names.
            t = Type.GetType(p, false);
            if (t != null)
            {
                NumDirects++;
                return t;
            }

            // Search through currently loaded assemblies.
            AppDomain domain = AppDomain.CurrentDomain;
            Assembly[] loadedAssemblies = domain.GetAssemblies();
            var loadedAssemblyNames = new HashSet<string>(
                loadedAssemblies.Select(a => a.GetName().Name),
                StringComparer.OrdinalIgnoreCase);

            // Search by namespace-qualified name in loaded assemblies.
            foreach (Assembly assy in loadedAssemblies)
            {
                Type t1 = assy.GetType(p, false);
                if (t1 != null)
                {
                    NumLoadedAssemblyFinds++;
                    return t1;
                }
            }


            // Try to load from runtime libraries if we have DependencyContext.
            // We might use the parsed name again, so save it here for use now and below.

            var parsedTypename = ClrTypeSpec.Parse(p);

            if (parsedTypename is not null)
            {
                // Split the type name to identify the namespace and simple name.
                // If we get something like
                //     System.Collections.Concurrent.ConcurrentDictionary`2[System.Object,System.Object]
                // we want to extract System.Collections.Concurrent as the namespace.
                // Worst case: we do a ClrTypeSpec.Parse and extract the namespace from there.
                // Easier, but I won't guarantee it:  move forward as long as we don't run into back characters, then back up to the last dot.

                string assemblyNameString = null;

                if (!string.IsNullOrWhiteSpace(parsedTypename?.AssemblyName))
                    assemblyNameString = parsedTypename.AssemblyName;
                else
                {
                    var baseName = parsedTypename.Name.DisplayName;   // Note: this does not include nested.
                    int lastDot = baseName.LastIndexOf('.');
                    if (lastDot > 0)
                        assemblyNameString = baseName.Substring(0, lastDot);
                    // If there is no dot, no point in moving forward. just leave assemblyNameString == null;].
                }

                if (!string.IsNullOrEmpty(assemblyNameString))
                {
                    var runtimeAssemblyNames = _runtimeAssemblyNames.Value;

                    // Try the full namespace as assembly name, then walk up the hierarchy.
                    // e.g., "Microsoft.AspNetCore.Builder" -> "Microsoft.AspNetCore" -> "Microsoft"
                    string probe = assemblyNameString;
                    while (probe != null)
                    {
                        try
                        {
                            var targetAssemblyName = new AssemblyName(probe);

                            if (runtimeAssemblyNames.TryGetValue(targetAssemblyName, out var path))
                            {
                                if (loadedAssemblyNames.Contains(probe))
                                {
                                    // Already loaded; earlier scan didn't find type. Keep walking.
                                }
                                else
                                {
                                    NumRuntimeAssemblyLoads++;
                                    var assy = string.IsNullOrWhiteSpace(path)
                                        ? Assembly.Load(targetAssemblyName)
                                        : Assembly.LoadFrom(path);
                                    var type = assy.GetType(p, false);
                                    if (type != null)
                                    {
                                        NumRuntimeAssemblyFinds++;
                                        return type;
                                    }
                                    // Assembly loaded but type not found. Continue walking up.
                                }
                            }
                        }
                        catch
                        {
                            // Ignore failures to load this particular assembly. Keep trying.
                        }

                        int lastDot = probe.LastIndexOf('.');
                        probe = lastDot > 0 ? probe.Substring(0, lastDot) : null;
                    }
                }
            }

            // Upstream scans every loaded type for a matching short name here, on Mono only.
            // MAGIC drops it: a bare name resolves through imports alone, on every runtime.

            //// Handle generic types and array types.
            //if (p.IndexOfAny(_triggerTypeChars) != -1)
            //{
            //return ClrTypeSpec2.GetTypeFromName(p, CurrentNSVar.deref() as Namespace);
            //}

            if (canCallClrTypeSpec && parsedTypename is not null)
            {
                var t1 = ClrTypeSpec.GetTypeFromParsedName(parsedTypename, ns);
                if (t1 is not null)
                {
                    NumParsing++;
                    return t1;
                }

            }
            //// Handle generic types and array types.
            //if (p.IndexOfAny(_triggerTypeChars) != -1)
            //{
            //    return ClrTypeSpec.GetTypeFromName(p);
            //}

            NumFails++;
            return null;
        }


        public static Type classForNameE(string p)
        {
            Type t = classForName(p);
            return t ?? throw new TypeNotFoundException(p);
        }

        #endregion

        #region Array interface

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static int alength(Array a)
        {
            return a.Length;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static Array aclone(Array a)
        {
            return (Array)a.Clone();
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object aget(Array a, int idx)
        {
            return a.GetValue(idx);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object aset(Array a, int idx, object val)
        {
            a.SetValue(val, idx);
            return val;
        }


      
        // overloads for array getters/setters

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object aget(Object[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static object aset(Object[] xs, int i, object v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static bool aget(bool[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static bool aset(bool[] xs, int i, bool v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char aget(char[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static char aset(char[] xs, int i, char v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte aget(byte[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static byte aset(byte[] xs, int i, byte v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte aget(sbyte[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static sbyte aset(sbyte[] xs, int i, sbyte v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short aget(short[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static short aset(short[] xs, int i, short v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort aget(ushort[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ushort aset(ushort[] xs, int i, ushort v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static int aget(int[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static int aset(int[] xs, int i, int v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint aget(uint[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static uint aset(uint[] xs, int i, uint v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long aget(long[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long aset(long[] xs, int i, long v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong aget(ulong[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static ulong aset(ulong[] xs, int i, ulong v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float aget(float[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static float aset(float[] xs, int i, float v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double aget(double[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double aset(double[] xs, int i, double v)
        {
            xs[i] = v;
            return v;
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static decimal aget(decimal[] xs, int i)
        {
            return xs[i];
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static decimal aset(decimal[] xs, int i, decimal v)
        {
            xs[i] = v;
            return v;
        }

        #endregion

        #region Things not in the Java version

        [Serializable]
        class DefaultComparer : IComparer, ISerializable
        {
            #region IComparer Members

            public int Compare(object x, object y)
            {
                return Util.compare(x, y);  // was ((IComparable)x).CompareTo(y); -- changed in Java rev 1145
            }

            #endregion

            #region core.clj compatibility

            //  Somewhere, there is an explicit call to compare
            [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1811:AvoidUncalledPrivateCode"), System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Performance", "CA1822:MarkMembersAsStatic")]
            public int compare(object x, object y)
            {
                return Util.compare(x, y);  // was ((IComparable)x).CompareTo(y);-- changed in Java rev 1145
            }

            #endregion

            #region ISerializable Members

            [System.Security.SecurityCritical]
            public void GetObjectData(SerializationInfo info, StreamingContext context)
            {
                info.SetType(typeof(DefaultComparerSerializationHelper));
            }

            [Serializable]
            class DefaultComparerSerializationHelper : IObjectReference
            {
                #region IObjectReference Members

                public object GetRealObject(StreamingContext context)
                {
                    return DefaultComparerInstance;
                }

                #endregion
            }


            #endregion
        }

        static public readonly IComparer DefaultComparerInstance = new DefaultComparer();


        // do we need this?
        //static Boolean HasTag(object o, object tag)
        //{
        //    return Util.equals(tag,,RT.get(RT.meta(o),TAG_KEY);
        //}

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static long nanoTime()
        {
            return DateTime.Now.Ticks * 100;
        }

        private static readonly Stopwatch _stopwatch = new Stopwatch();

        public static object StartStopwatch()
        {
            _stopwatch.Reset();
            _stopwatch.Start();
            return null;
        }

        public static double StopStopwatch()
        {
            _stopwatch.Stop();
            return _stopwatch.Elapsed.TotalMilliseconds;
        }


        
        // In core.clj, we see (cast Number x)  in a number of numeric methods.
        // There is no Number wrapper here.
        // The intent is:  if x is not a numeric value, throw a ClassCastException (Java),
        //                 else return x
        // And here it is:
        public static object NumberCast(object x)
        {
            if (!Util.IsNumeric(x))
                throw new InvalidCastException("Expected a number");
            return x;
        }

        // The Java guys use Class.cast to do casting.
        // We don't have that.
        // Perhaps this will work.
        // NOPE!
        //public static object Cast(Type t, object o)
        //{
        //    return Type.DefaultBinder.ChangeType(o, t, null);
        //}


        // The Java version goes through Array.sort to do this,
        // but I don't have a way to pass a comparator.

        class ComparerConverter : IComparer, IComparer<object>
        {
            readonly IFn _fn;

            public ComparerConverter(IFn fn)
            {
                _fn = fn;
            }

            #region IComparer Members

            public int  Compare(object x, object y)
            {
                var comparer = _fn as System.Collections.IComparer;
                if(comparer != null)
                {
                    return comparer.Compare(x, y);
                }
                else
                {
                    // copied from AFunction.Compare -nasser
                    object o = _fn.invoke(x, y);

                    if (o is Boolean)
                    {
                        if (RT.booleanCast(o))
                            return -1;
                        return RT.booleanCast(_fn.invoke(y, x)) ? 1 : 0;
                    }
                    return Util.ConvertToInt(o);
                }
            }

            #endregion
        }

        public static void SortArray(Array a, IFn fn)
        {
                Array.Sort(a, new ComparerConverter(fn));
        }

        public static ISeq SortedSeq(ASeq a, IFn fn)
        {
                return seq(a.OrderBy(x => x, new ComparerConverter(fn)));
        }

        static readonly Random _random = new Random();

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static double random()
        {
            lock (_random)
            {
                return _random.NextDouble();
            }
        }


        public static string CultureToString(object x)
        {
            return String.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}", x);
        }


        // Surprisingly hard, due to non-BMP (multiple character) codes.
        // This solution from http://stackoverflow.com/questions/228038/best-way-to-reverse-a-string-in-c-2-0
        public static string StringReverse(string input)
        {
            if (input == null)
                throw new ArgumentNullException("input");

            // allocate a buffer to hold the output
            char[] output = new char[input.Length];
            for (int outputIndex = 0, inputIndex = input.Length - 1; outputIndex < input.Length; outputIndex++, inputIndex--)
            {
                // check for surrogate pair
                if (input[inputIndex] >= 0xDC00 && input[inputIndex] <= 0xDFFF &&
                        inputIndex > 0 && input[inputIndex - 1] >= 0xD800 && input[inputIndex - 1] <= 0xDBFF)
                {
                    // preserve the order of the surrogate pair code units
                    output[outputIndex + 1] = input[inputIndex];
                    output[outputIndex] = input[inputIndex - 1];
                    outputIndex++;
                    inputIndex--;
                }
                else
                {
                    output[outputIndex] = input[inputIndex];
                }
            }

            return new string(output);
        }

        private static readonly bool _isRunningOnMono = Type.GetType("Mono.Runtime") != null;

        public static bool IsRunningOnMono { get { return _isRunningOnMono; } }

        #endregion

        # region Loading/compiling

        public static void LoadAssembly(string fullPath, string relativePath)
        {
            try
            {
                Var.pushThreadBindings(RT.map(CurrentNSVar, CurrentNSVar.deref(),
                    WarnOnReflectionVar, WarnOnReflectionVar.deref(),
                    RT.UncheckedMathVar, RT.UncheckedMathVar.deref()));
                var assy = Assembly.LoadFrom(fullPath);
                Compiler.InitAssembly(assy, relativePath);
            }
            finally
            {
                Var.popThreadBindings();
            }
        }

        public static bool TryLoadInitType(string relativePath)
        {
            try
            {
                Var.pushThreadBindings(RT.map(CurrentNSVar, CurrentNSVar.deref(),
                    WarnOnReflectionVar, WarnOnReflectionVar.deref(),
                    RT.UncheckedMathVar, RT.UncheckedMathVar.deref()));
                return Compiler.TryLoadInitType(relativePath);
            }
            finally
            {
                Var.popThreadBindings();
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static void load(String relativePath)
        {
            load(relativePath, true);
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static void load(String relativePath, Boolean failIfNotFound)
        {
            LoadVar.invoke(relativePath, failIfNotFound);
        }

        private static void MaybeLoadCljScript(string cljname)
        {
            LoadCljScript(cljname, false);
        }

        public static void LoadCljScript(string cljname)
        {
            LoadCljScript(cljname, true);
        }

        public static void LoadCljScript(string cljname, bool failIfNotFound)
        {
            FileInfo cljInfo = FindFile(cljname);
            if (cljInfo != null)
                LoadScript(cljInfo,cljname);
            else if (failIfNotFound)
                throw new FileNotFoundException(String.Format("Could not locate Clojure resource on {0}", ClojureLoadPathString));
        }

        public static void LoadScript(FileInfo cljInfo, string relativePath)
        {
            using (TextReader rdr = cljInfo.OpenText())
                Compiler.load(rdr, cljInfo.FullName, cljInfo.Name, relativePath);
        }

        public static void Compile(FileInfo cljInfo, string relativePath)
        {
            Compiler.RequiredBackend("compile", cljInfo.FullName).CompileFile(cljInfo, relativePath);
        }

        static FileInfo FindFile(string path, string filename)
        {
            return (FileInfo)RT.var("clojure.core", "find-file").invoke(path, filename);
        }

        public static FileInfo FindFile(string fileName)
        {
            return (FileInfo)RT.var("clojure.core", "find-file").invoke(fileName);
        }

        static Stream GetEmbeddedResourceStream(string resourceName, out Assembly containingAssembly)
        {
            containingAssembly = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (!asm.IsDynamic)
                {
                    try
                    {
                        var stream = asm.GetManifestResourceStream(resourceName);
                        if (stream != null)
                        {
                            containingAssembly = asm;
                            return stream;
                        }
                    }
                    catch (ArgumentException)
                    {
                    }
                    catch (IOException)
                    {
                    }
                    catch (NotImplementedException)
                    {
                    }
                    catch (BadImageFormatException)
                    {
                    }
                    catch (NotSupportedException)
                    {
                        // Hopefully only dynamic assemblies
                        // We catch them above because we know dynamic assemblies do not support this
                    }
                }
            }
            return null;
        }

        static byte[] ReadStreamBytes(Stream stream)
        {
            try
            {
                var len = stream.Length;
                var data = new byte[len];
                stream.Read(data, 0, (int)len);
                return data;
            }
            finally
            {
                stream.Dispose();
            }
        }

        // duck typing stderr plays nice with e.g. swank 
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1709:IdentifiersShouldBeCasedCorrectly")]
        public static TextWriter errPrintWriter()
        {
            object w = ErrVar.deref();

            TextWriter tw = w as TextWriter;

            if (tw != null)
                return tw;

            Stream s = w as Stream;

            if (s != null)
                return new StreamWriter(s);

            throw new ArgumentException("Unknown type for *err*");
        }


        #endregion
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Naming", "CA1726:UsePreferredTerms", MessageId = "Flag")]
    public static class RuntimeBootstrapFlag
    {
        /// <summary>
        /// Disable file loading
        /// </summary>
        /// <remarks>Prevent the load method from searching the file system for .clj and .clj.dll files.
        /// Used in production systems when all namespaces are to be found in loaded assemblies.</remarks>
        public static bool DisableFileLoad = false;
    }
}
