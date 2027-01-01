using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using EFT;
using EFT.Interactive;
using EFT.UI;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Ciallo.KeycardDoorBreach
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInProcess("EscapeFromTarkov.exe")]
    public class Plugin : BasePlugin
    {
        public const string PluginGuid = "ciallo.keycarddoorbreach";
        public const string PluginName = "KeycardDoor simplified + 100% DoorBreach";
        public const string PluginVersion = "1.3.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<bool> AlwaysBreachSuccess;

        public override void Load()
        {
            Log = base.Log;
            AlwaysBreachSuccess = Config.Bind(
                "General",
                "AlwaysBreachSuccess",
                false,
                "Forced Door Breaching Success");

            int enabledPatches = 0;
            enabledPatches += EnablePatch(new Patch_KeycardDoorActions());
            enabledPatches += EnablePatch(new Patch_IsBreachAngle());
            enabledPatches += EnablePatch(new Patch_IsOnBreachSide());
            enabledPatches += EnablePatch(new Patch_GetInteractionParameters());
            enabledPatches += EnablePatch(new Patch_SetInitialSyncState());
            enabledPatches += EnablePatch(new Patch_SyncInteractState());
            enabledPatches += EnablePatch(new Patch_KickOpenConfirmed());
            enabledPatches += EnablePatch(new Patch_KickOpenPosition());
            enabledPatches += EnablePatch(new Patch_FailBreach());
            enabledPatches += EnablePatch(new Patch_DoorAwake());
            Log.LogInfo($"{PluginName} v{PluginVersion} loaded; {enabledPatches}/10 patches enabled.");
        }

        internal static bool IsAlwaysBreachSuccess =>
            AlwaysBreachSuccess != null && AlwaysBreachSuccess.Value;

        private static int EnablePatch(ModulePatch patch)
        {
            try
            {
                patch.Enable();
                return 1;
            }
            catch (Exception ex)
            {
                Log.LogError($"Failed to enable patch {patch.GetType().Name}: {ex}");
                return 0;
            }
        }
    }

    internal sealed class Patch_KeycardDoorActions : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(InteractionContextHelper),
                nameof(InteractionContextHelper.GetAvailableActions),
                new[] { typeof(GamePlayerOwner), typeof(IInteractive) });

        [PatchPrefix]
        private static bool Prefix(
            GamePlayerOwner owner,
            IInteractive interactive,
            ref AvailableInteractionState __result)
        {
            var keycardDoor = interactive.TryCast<KeycardDoor>();
            if (keycardDoor == null)
            {
                return true;
            }

            __result = InteractionContextHelper.GetAvailableActions(owner, (Door)keycardDoor);
            return false;
        }
    }

    internal sealed class Patch_IsBreachAngle : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Door),
                nameof(Door.IsBreachAngle),
                new[] { typeof(Vector3) });

        [PatchPrefix]
        private static bool Prefix(ref bool __result)
        {
            if (!Plugin.IsAlwaysBreachSuccess)
            {
                return true;
            }

            __result = true;
            return false;
        }
    }

    internal sealed class Patch_IsOnBreachSide : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Door),
                nameof(Door.IsOnBreachSide),
                new[] { typeof(Vector3) });

        [PatchPrefix]
        private static bool Prefix(ref bool __result)
        {
            if (!Plugin.IsAlwaysBreachSuccess)
            {
                return true;
            }

            __result = true;
            return false;
        }
    }

    internal sealed class Patch_GetInteractionParameters : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Door),
                nameof(Door.GetInteractionParameters),
                new[] { typeof(Vector3) });

        [PatchPrefix]
        private static void Prefix(Door __instance)
        {
            if (Plugin.IsAlwaysBreachSuccess)
            {
                DoorBreachFix.AllowBreach(__instance, nameof(Door.GetInteractionParameters));
            }
        }
    }

    internal sealed class Patch_SetInitialSyncState : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(Door), nameof(Door.SetInitialSyncState));

        [PatchPostfix]
        private static void Postfix(Door __instance)
        {
            if (Plugin.IsAlwaysBreachSuccess)
            {
                DoorBreachFix.AllowBreach(__instance, nameof(Door.SetInitialSyncState));
            }
        }
    }

    internal sealed class Patch_SyncInteractState : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(Door), nameof(Door.SyncInteractState));

        [PatchPostfix]
        private static void Postfix(Door __instance)
        {
            if (Plugin.IsAlwaysBreachSuccess)
            {
                DoorBreachFix.AllowBreach(__instance, nameof(Door.SyncInteractState));
            }
        }
    }

    internal sealed class Patch_KickOpenConfirmed : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Door),
                nameof(Door.KickOpen),
                new[] { typeof(bool) });

        [PatchPrefix]
        private static void Prefix(Door __instance)
        {
            if (Plugin.IsAlwaysBreachSuccess)
            {
                DoorBreachFix.Prepare(__instance, "KickOpen(bool)");
            }
        }
    }

    internal sealed class Patch_KickOpenPosition : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Door),
                nameof(Door.KickOpen),
                new[] { typeof(Vector3), typeof(bool) });

        [PatchPrefix]
        private static void Prefix(Door __instance)
        {
            if (Plugin.IsAlwaysBreachSuccess)
            {
                DoorBreachFix.Prepare(__instance, "KickOpen(Vector3, bool)");
            }
        }
    }

    internal sealed class Patch_FailBreach : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(Door),
                nameof(Door.FailBreach),
                new[] { typeof(Vector3) });

        [PatchPrefix]
        private static bool Prefix(Door __instance)
        {
            if (!Plugin.IsAlwaysBreachSuccess)
            {
                return true;
            }

            if (DoorBreachFix.ForceOpen(__instance, nameof(Door.FailBreach)))
            {
                return false;
            }

            Plugin.Log.LogWarning("[Breach] Forced open failed; allowing the game's original FailBreach routine.");
            return true;
        }
    }

    internal sealed class Patch_DoorAwake : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(typeof(Door), nameof(Door.OnAwake));

        [PatchPostfix]
        private static void Postfix(Door __instance)
        {
            if (Plugin.IsAlwaysBreachSuccess)
            {
                DoorBreachFix.AllowBreach(__instance, nameof(Door.OnAwake));
            }
        }
    }

    internal static class DoorBreachFix
    {
        private const EDoorState BlockingStates =
            EDoorState.Locked |
            EDoorState.Sealed |
            EDoorState.SealingInteraction |
            EDoorState.UnsealingInteraction |
            EDoorState.Breaching;

        internal static void AllowBreach(Door door, string source)
        {
            TryStep(door, source, "CanBeBreached", () => door.CanBeBreached = true);
            TryStep(door, source, "CanInteractWithBreach", () => door.CanInteractWithBreach = true);
            TryStep(door, source, "CanBeSealed", () => door.CanBeSealed = false);
        }

        internal static void Prepare(Door door, string source)
        {
            AllowBreach(door, source);
            TryStep(door, source, "CancelInteraction", door.CancelInteraction);
            TryStep(door, source, "DropSealing", door.DropSealing);
            TryStep(door, source, "Unseal", door.Unseal);

            TryStep(door, source, "Unlock", () =>
            {
                if ((door.DoorState & EDoorState.Locked) != 0)
                {
                    door.Unlock();
                }
            });

            TryStep(door, source, "ClearBlockingStates", () =>
            {
                var state = door.DoorState;
                var cleared = (EDoorState)((int)state & ~(int)BlockingStates);
                if (cleared != state)
                {
                    door.DoorState = cleared == EDoorState.None ? EDoorState.Shut : cleared;
                }
            });
        }

        internal static bool ForceOpen(Door door, string source)
        {
            Prepare(door, source);
            TryStep(door, source, "Unlock", door.Unlock);

            if (TryStep(door, source, "Interact(Open)", () =>
                door.Interact(new InteractionResult(EInteractionType.Open))) && IsOpen(door, source))
            {
                return true;
            }

            bool stateSet = TryStep(door, source, "DoorState=Open", () =>
                door.DoorState = EDoorState.Open);
            TryStep(door, source, "SetOpenAngle", () =>
                door.CurrentAngle = door.GetAngle(EDoorState.Open));
            TryStep(door, source, "AnimateOpen", () =>
                door.StartCoroutine(door.SmoothDoorOpenCoroutine(EDoorState.Open, true, 8f)));

            return IsOpen(door, source) || stateSet;
        }

        private static bool IsOpen(Door door, string source)
        {
            bool open = false;
            TryStep(door, source, "ReadDoorState", () =>
                open = (door.DoorState & EDoorState.Open) != 0);
            return open;
        }

        private static bool TryStep(Door door, string source, string operation, Action action)
        {
            if (door == null)
            {
                Plugin.Log.LogWarning($"[Breach] {source}/{operation} skipped: door is null.");
                return false;
            }

            try
            {
                action();
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning($"[Breach] {source}/{operation} failed: {ex}");
                return false;
            }
        }
    }
}
