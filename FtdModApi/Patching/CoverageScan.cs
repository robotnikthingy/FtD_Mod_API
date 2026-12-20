using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace FtdModApi.Patching
{
    /// <summary>
    /// Helpers for the offline patch checker's coverage checks. Some features redirect every game method that reads a certain
    /// value. A game update can add another reader: every patch still attaches, and the new code is simply missed. These scans
    /// look through the whole game assembly for readers that aren't on our lists.
    /// </summary>
    internal static class CoverageScan
    {
        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        internal static IEnumerable<Type> TopLevelTypes(Assembly assembly)
        {
            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                types = e.Types.Where(t => t != null).ToArray();
            }
            return types.Where(t => t.DeclaringType == null);
        }

        /// <summary>Every method and constructor with code in a type and the types nested in it (lambdas live there).</summary>
        internal static IEnumerable<MethodBase> MethodsOf(Type top)
        {
            var types = new List<Type> { top };
            for (int i = 0; i < types.Count; i++) types.AddRange(types[i].GetNestedTypes(All));
            foreach (var t in types)
            {
                if (t.IsGenericTypeDefinition) continue;
                foreach (var m in t.GetMethods(All).Cast<MethodBase>().Concat(t.GetConstructors(All)))
                    if (!m.IsAbstract && !m.IsGenericMethodDefinition) yield return m;
            }
        }

        internal static string Name(MethodBase m)
        {
            var name = m.Name;
            for (var t = m.DeclaringType; t != null; t = t.DeclaringType) name = t.Name + "." + name;
            return name;
        }
    }
}
