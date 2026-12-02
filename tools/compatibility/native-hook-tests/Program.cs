using System;
using ImperiumOfMan;

void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
bool Valid(Type native, string method, Type returns, Type patch)
{
    var result = NativeHookContract.TryValidate(native, method, returns, patch, out var original, out var reason);
    Check(result ? original != null && reason == null : original == null && !string.IsNullOrEmpty(reason),
        "Result must include either resolved method or precise diagnostic");
    return result;
}
Check(Valid(typeof(StableTarget), "Process", typeof(void), typeof(ProcessPatch)), "exact legacy processing");
Check(!Valid(typeof(RenamedTarget), "Process", typeof(void), typeof(ProcessPatch)), "renamed parameter");
Check(!Valid(typeof(ChangedTarget), "Process", typeof(void), typeof(ProcessPatch)), "changed parameter type");
Check(!Valid(typeof(OverloadedTarget), "Process", typeof(void), typeof(ProcessPatch)), "ambiguous overload");
Check(!Valid(typeof(MissingTarget), "Process", typeof(void), typeof(ProcessPatch)), "missing method");
Check(Valid(typeof(StableTarget), "Hint", typeof(void), typeof(HintPatch)), "private native field");
Check(Valid(typeof(InheritedFieldTarget), "Hint", typeof(void), typeof(HintPatch)), "inherited native field");
Check(!Valid(typeof(RenamedFieldTarget), "Hint", typeof(void), typeof(HintPatch)), "renamed field");
Check(!Valid(typeof(WrongFieldTarget), "Hint", typeof(void), typeof(HintPatch)), "changed field type");
Check(!Valid(typeof(StaticFieldTarget), "Hint", typeof(void), typeof(HintPatch)), "static field rejected");
Check(!Valid(typeof(StableTarget), "Process", typeof(void), typeof(InstancePatch)), "wrong instance binding");
Check(Valid(typeof(StableTarget), "Process", typeof(void), typeof(ExactInstancePatch)), "exact instance");
Check(Valid(typeof(Spawner), "Spawn", typeof(Spawned), typeof(SpawnPatch)), "native result and argument");
Check(!Valid(typeof(ChangedSpawner), "Spawn", typeof(Spawned), typeof(SpawnPatch)), "changed return type");
Check(!Valid(typeof(Spawner), "Spawn", typeof(Spawned), typeof(UnknownBindingPatch)), "unknown special argument");
Console.WriteLine("Native hook contract checks passed (15 cases).");

class StableTarget { private string _hintPanel = ""; public void Process(out bool interruptProcessing) { interruptProcessing = true; } public void Hint(int inputMode) {} }
class RenamedTarget { public void Process(out bool stop) { stop = true; } }
class ChangedTarget { public void Process(bool interruptProcessing) {} }
class OverloadedTarget { public void Process(out bool interruptProcessing) { interruptProcessing = true; } public void Process(int mode) {} }
class MissingTarget {}
class BaseTarget { private string _hintPanel = ""; }
class InheritedFieldTarget : BaseTarget { public void Hint(int inputMode) {} }
class RenamedFieldTarget { private string _panel = ""; public void Hint(int inputMode) {} }
class WrongFieldTarget { private int _hintPanel; public void Hint(int inputMode) {} }
class StaticFieldTarget { private static string _hintPanel = ""; public void Hint(int inputMode) {} }
class Spawned {}
class Spawner { public static Spawned Spawn(string mobClassId) => new Spawned(); }
class ChangedSpawner { public static object Spawn(string mobClassId) => new object(); }
static class ProcessPatch { private static bool Prefix(ref bool interruptProcessing) => true; }
static class HintPatch { private static void Postfix(string ____hintPanel, int inputMode) {} }
static class InstancePatch { private static void Postfix(ChangedTarget __instance) {} }
static class ExactInstancePatch { private static void Postfix(StableTarget __instance) {} }
static class SpawnPatch { private static void Postfix(string mobClassId, Spawned __result) {} }
static class UnknownBindingPatch { private static void Postfix(int __unknown) {} }
