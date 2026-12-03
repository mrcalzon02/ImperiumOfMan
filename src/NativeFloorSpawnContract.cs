using System;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace ImperiumOfMan
{
    // Do not emit a MemberRef to either branch's SpawnItem overload. The
    // C# compiler otherwise bakes optional arguments into the call site.
    internal sealed class NativeFloorSpawnContract
    {
        internal MethodInfo Method { get; }
        private readonly object[] _defaults;

        private NativeFloorSpawnContract(MethodInfo method, object[] defaults)
        {
            Method = method;
            _defaults = defaults;
        }

        internal static NativeFloorSpawnContract Resolve(Type system, Type[] required, out string reason)
        {
            reason = null;
            if (required == null || required.Length != 4)
            {
                reason = "Expected four required argument types.";
                return null;
            }

            var matches = system.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Where(method =>
                {
                    if (method.Name != "SpawnItem" || method.ReturnType != typeof(void) ||
                        method.ContainsGenericParameters) return false;
                    var p = method.GetParameters();
                    if (p.Length != 6 && p.Length != 7) return false;
                    if (!p.Take(4).Select(x => x.ParameterType).SequenceEqual(required)) return false;
                    if (p[4].ParameterType != typeof(float) || p[5].ParameterType != typeof(bool) ||
                        (p.Length == 7 && p[6].ParameterType != typeof(bool))) return false;
                    // Both reviewed APIs have optional trailing parameters.
                    // Reproduce their own defaults, including any added beta flag.
                    return p.Skip(4).All(x => x.IsOptional && x.HasDefaultValue &&
                        x.DefaultValue != null && x.DefaultValue.GetType() == x.ParameterType);
                }).ToArray();
            if (matches.Length != 1)
            {
                reason = "Expected exactly one reviewed six/seven-argument floor-spawn overload; found " + matches.Length;
                return null;
            }
            var native = matches[0];
            return new NativeFloorSpawnContract(native, native.GetParameters().Skip(4).Select(p => p.DefaultValue).ToArray());
        }

        internal void Invoke(object floor, object grid, object item, object position)
        {
            var arguments = new object[4 + _defaults.Length];
            arguments[0] = floor;
            arguments[1] = grid;
            arguments[2] = item;
            arguments[3] = position;
            Array.Copy(_defaults, 0, arguments, 4, _defaults.Length);
            try
            {
                Method.Invoke(null, arguments);
            }
            catch (TargetInvocationException error) when (error.InnerException != null)
            {
                // A real native failure must remain visible, not be swallowed
                // or retried (which could duplicate a spawned item).
                ExceptionDispatchInfo.Capture(error.InnerException).Throw();
                throw;
            }
        }
    }
}
