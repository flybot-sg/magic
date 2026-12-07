using System;
using System.Reflection;
using System.Reflection.Emit;
#if NET
using Lokad.ILPack;
#endif

namespace Magic
{
    public static class Emission
    {
        public static AssemblyBuilder DefineDynamicAssembly(AssemblyName name, AssemblyBuilderAccess access)
        {
#if NET
            return AssemblyBuilder.DefineDynamicAssembly(name, access);
#else
            return AppDomain.CurrentDomain.DefineDynamicAssembly(name, access);
#endif
        }

        public static void EmitAssembly(AssemblyBuilder assy, string filename)
        {
#if NET
            var generator = new AssemblyGenerator();
            generator.GenerateAssembly(assy, filename);
#else
            assy.Save(filename);
#endif
        }
    }
}