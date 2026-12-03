using System;
using ImperiumOfMan;
using System.IO;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

if (args.Length != 0)
{
    if (args.Length != 1) throw new Exception("Expected one candidate DLL path.");
    using var pe = new PEReader(File.OpenRead(args[0]));
    var metadata = pe.GetMetadataReader();
    int forbidden = 0;
    foreach (var handle in metadata.MemberReferences)
    {
        var member = metadata.GetMemberReference(handle);
        if (metadata.GetString(member.Name) != "SpawnItem" || member.Parent.Kind != HandleKind.TypeReference) continue;
        var owner = metadata.GetTypeReference((TypeReferenceHandle)member.Parent);
        if (metadata.GetString(owner.Namespace) == "MGSC" && metadata.GetString(owner.Name) == "ItemOnFloorSystem") forbidden++;
    }
    if (forbidden != 0) throw new Exception("Direct native floor SpawnItem MemberRefs remain: " + forbidden);
    Console.WriteLine("Candidate floor-spawn ABI audit passed: zero direct ItemOnFloorSystem.SpawnItem MemberRefs.");
    return;
}


void Check(bool ok, string message) { if (!ok) throw new Exception(message); }
bool Valid(Type native, string method, Type returns, Type patch, params string[] writable)
{
    var result = NativeHookContract.TryValidate(native, method, returns, patch, out var original, out var reason, writable);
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
Check(Valid(typeof(VisualTarget), "Render", typeof(void), typeof(ActorIdPatch), "actorId"), "reviewed writable argument");
Check(!Valid(typeof(VisualTarget), "Render", typeof(void), typeof(ActorIdPatch)), "unreviewed by-value argument rewrite rejected");
Check(Valid(typeof(VisualTarget), "Render", typeof(void), typeof(MuzzlePatch), "____muzzle"), "reviewed writable field");
Check(!Valid(typeof(ReadonlyVisualTarget), "Render", typeof(void), typeof(MuzzlePatch), "____muzzle"), "readonly field cannot be rewritten");
Check(Valid(typeof(Spawner), "Spawn", typeof(Spawned), typeof(ReplaceResultPatch), "__result"), "reviewed writable result");
Console.WriteLine("Native hook contract checks passed (15 cases).");
Console.WriteLine("Native visual hook contract checks passed (5 additional cases).");
var required = new[] { typeof(FloorStub), typeof(GridStub), typeof(ItemStub), typeof(PositionStub) };
var floor = new FloorStub(); var grid = new GridStub(); var item = new ItemStub(); var pos = new PositionStub(7);
var legacy = NativeFloorSpawnContract.Resolve(typeof(LegacyFloor), required, out var legacyReason);
Check(legacy != null && legacyReason == null && legacy.Method.GetParameters().Length == 6, "stable floor ABI");
legacy.Invoke(floor, grid, item, pos);
Check(LegacyFloor.Calls == 1 && LegacyFloor.Delay == 0f && LegacyFloor.Examined && LegacyFloor.Item == item && LegacyFloor.Position.Value == 7, "stable native defaults and identity");
var beta = NativeFloorSpawnContract.Resolve(typeof(BetaFloor), required, out var betaReason);
Check(beta != null && betaReason == null && beta.Method.GetParameters().Length == 7, "beta floor ABI");
beta.Invoke(floor, grid, item, pos);
Check(BetaFloor.Calls == 1 && BetaFloor.Delay == 0.5f && !BetaFloor.First && BetaFloor.Second && BetaFloor.Item == item, "beta native defaults and identity");
Check(NativeFloorSpawnContract.Resolve(typeof(AmbiguousFloor), required, out _) == null, "ambiguous native ABI rejected");
Check(NativeFloorSpawnContract.Resolve(typeof(WrongReturnFloor), required, out _) == null, "wrong return type rejected");
Check(NativeFloorSpawnContract.Resolve(typeof(RequiredTailFloor), required, out _) == null, "required unknown tail rejected");
Check(NativeFloorSpawnContract.Resolve(typeof(MissingFloor), required, out _) == null, "missing native ABI rejected");
Console.WriteLine("Native floor-spawn contract checks passed (8 cases).");
for (int rank = 0; rank <= 4; rank++)
    Check(RapidDeploymentPolicy.Apply(1, rank, true) == rank + 1, "native placement range rank " + rank);
Check(RapidDeploymentPolicy.Apply(1, 4, false) == 1, "non-machine range unchanged");
Check(RapidDeploymentPolicy.Apply(6, 4, true) == 6, "larger native placement bonus preserved");
Check(RapidDeploymentPolicy.Apply(1, 100, true) == 5, "range rank capped");
Check(Valid(typeof(PlacementTargetStub), "Configure", typeof(void), typeof(PlacementRangePatchStub), "____maxRange"), "reviewed writable placement range");
Check(!Valid(typeof(PlacementTargetStub), "Configure", typeof(void), typeof(PlacementRangePatchStub)), "unreviewed range write rejected");
Check(!Valid(typeof(ReadonlyPlacementTargetStub), "Configure", typeof(void), typeof(PlacementRangePatchStub), "____maxRange"), "readonly range rejected");
Console.WriteLine("Rapid deployment policy and hook checks passed (11 cases).");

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

class VisualTarget { private string _muzzle = ""; public void Render(string actorId) {} }
class ReadonlyVisualTarget { private readonly string _muzzle = ""; public void Render(string actorId) {} }
static class ActorIdPatch { private static void Prefix(ref string actorId) {} }
static class MuzzlePatch { private static bool Prefix(ref string ____muzzle) => true; }
static class ReplaceResultPatch { private static void Postfix(ref Spawned __result) {} }

class FloorStub {}
class GridStub {}
class ItemStub {}
readonly record struct PositionStub(int Value);
class LegacyFloor {
    public static int Calls; public static float Delay; public static bool Examined; public static ItemStub Item; public static PositionStub Position;
    public static void SpawnItem(FloorStub floor, GridStub grid, ItemStub item, PositionStub pos, float visualDelay = 0f, bool updateExamined = true) { Calls++; Delay = visualDelay; Examined = updateExamined; Item = item; Position = pos; }
    public static ItemStub SpawnItem(FloorStub floor, GridStub grid, string id, PositionStub pos, float delay = 0f, bool randomize = true, bool examined = true) => new ItemStub();
}
class BetaFloor {
    public static int Calls; public static float Delay; public static bool First, Second; public static ItemStub Item;
    public static void SpawnItem(FloorStub floor, GridStub grid, ItemStub item, PositionStub pos, float visualDelay = 0.5f, bool first = false, bool second = true) { Calls++; Delay = visualDelay; First = first; Second = second; Item = item; }
}
class AmbiguousFloor {
    public static void SpawnItem(FloorStub a, GridStub b, ItemStub c, PositionStub d, float delay = 0f, bool flag = true) {}
    public static void SpawnItem(FloorStub a, GridStub b, ItemStub c, PositionStub d, float delay = 0f, bool flag = true, bool extra = false) {}
}
class WrongReturnFloor { public static int SpawnItem(FloorStub a, GridStub b, ItemStub c, PositionStub d, float delay = 0f, bool flag = true) => 1; }
class RequiredTailFloor { public static void SpawnItem(FloorStub a, GridStub b, ItemStub c, PositionStub d, float delay, bool flag) {} }
class MissingFloor {}

class PlacementTargetStub { private int _maxRange; public void Configure(ItemStub item, bool isSpendTurn, bool returnToInventoryOnCancel = true) {} }
class ReadonlyPlacementTargetStub { private readonly int _maxRange; public void Configure(ItemStub item, bool isSpendTurn, bool returnToInventoryOnCancel = true) {} }
static class PlacementRangePatchStub { private static void Postfix(ItemStub item, ref int ____maxRange) {} }
