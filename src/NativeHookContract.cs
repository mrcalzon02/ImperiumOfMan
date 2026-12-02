using System;
using System.Linq;
using System.Reflection;

namespace ImperiumOfMan
{
    // Conservative preflight for the small set of reviewed optional Harmony
    // Prefix/Postfix adapters. No Unity or Harmony dependencies, so changed API
    // contracts can be regression-tested independently of the game installation.
    internal static class NativeHookContract
    {
        private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic |
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

        internal static bool TryValidate(Type target, string name, Type returnType, Type patch,
            out MethodInfo original, out string reason, params string[] writableValueBindings)
        {
            original = null;
            reason = null;
            var matches = target.GetMethods(Declared).Where(m => m.Name == name).ToArray();
            if (matches.Length != 1)
            {
                reason = "Expected one declared native method " + target.FullName + "." + name +
                    "; found " + matches.Length;
                return false;
            }
            var candidate = matches[0];
            if (candidate.ContainsGenericParameters || candidate.IsAbstract || candidate.ReturnType != returnType)
            {
                reason = "Changed native return type or unsupported method: " + name;
                return false;
            }

            var hooks = patch.GetMethods(Declared).Where(m => m.Name == "Prefix" || m.Name == "Postfix").ToArray();
            if (hooks.Length == 0 || hooks.GroupBy(m => m.Name).Any(g => g.Count() != 1))
            {
                reason = "Missing or ambiguous reviewed Prefix/Postfix";
                return false;
            }
            var parameters = candidate.GetParameters();
            foreach (var hook in hooks)
            {
                if (!hook.IsStatic || hook.ContainsGenericParameters ||
                    (hook.ReturnType != typeof(void) && (hook.Name != "Prefix" || hook.ReturnType != typeof(bool))))
                {
                    reason = "Unsupported hook declaration: " + hook.Name;
                    return false;
                }

                foreach (var parameter in hook.GetParameters())
                {
                    string key = parameter.Name;
                    Type expected = null;
                    bool writableValue = false;
                    if (key == "__instance")
                    {
                        if (!candidate.IsStatic) expected = target;
                    }
                    else if (key == "__result")
                    {
                        if (candidate.ReturnType != typeof(void))
                        {
                            expected = candidate.ReturnType;
                            writableValue = !expected.IsByRef;
                        }
                    }
                    else if (key != null && key.StartsWith("___", StringComparison.Ordinal))
                    {
                        // Harmony removes exactly three underscores. Thus
                        // ____hintPanel means the native field "_hintPanel".
                        var field = FindInstanceField(target, key.Substring(3));
                        expected = field?.FieldType;
                        writableValue = field != null && !field.IsInitOnly && !field.IsLiteral;
                    }
                    else if (key != null && !key.StartsWith("__", StringComparison.Ordinal))
                    {
                        var nativeParameter = parameters.SingleOrDefault(p => p.Name == key);
                        expected = nativeParameter?.ParameterType;
                        writableValue = nativeParameter != null && !nativeParameter.IsIn && !expected.IsByRef;
                    }
                    // Harmony can inject a writable reference to a native by-value
                    // argument, result or field. Permit only explicitly reviewed
                    // injection names, not arbitrary signature drift.
                    bool reviewedWrite = expected != null && writableValue &&
                        writableValueBindings != null && writableValueBindings.Contains(key) &&
                        parameter.ParameterType.IsByRef &&
                        parameter.ParameterType.GetElementType() == expected;
                    if (expected == null || (expected != parameter.ParameterType && !reviewedWrite))
                    {
                        reason = "Missing or changed native binding " + hook.Name + "." + key +
                            " (native=" + (expected?.FullName ?? "missing") +
                            ", patch=" + parameter.ParameterType.FullName + ")";
                        return false;
                    }
                }
            }
            original = candidate;
            return true;
        }

        private static FieldInfo FindInstanceField(Type type, string name)
        {
            for (var current = type; current != null; current = current.BaseType)
            {
                var field = current.GetField(name, Declared);
                if (field != null) return field.IsStatic ? null : field;
            }
            return null;
        }
    }
}
