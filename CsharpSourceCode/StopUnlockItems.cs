using HarmonyLib;
using System.Collections.Generic;
using System.Reflection;
namespace DressmakerArchipelago
{

    [HarmonyPatch]
    public class StopUnlockMods
    {
        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(AccessTools.TypeByName("DressmakerMods.FabricAvailability"), "RestoreEarnedUnlocks");
        }
        [HarmonyPrefix]
        public static bool StopModdedUnlocks()
        {
            Plugin.Logger.LogInfo("Skipped Modded Unlocks");

            return false;
        }
    }
    [HarmonyPatch]
    public class StopVanillaUnlock
    {
        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(AccessTools.TypeByName("FrontDesk"), "PlayProgressChange");
        }
        [HarmonyPrefix]
        public static bool StopVanillaUnlocks()
        {
            Plugin.Logger.LogInfo("Skipped progress vanilla Unlocks");

            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerProgress), "ApplyUnlocksForPrestigeLevel")]
    public class StopUnlockFabrics
    {
        [HarmonyPrefix]
        public static bool OverridePrestigeUnlocks(PlayerProgress __instance, int level)
        {
            if (UnlockItems.isLoaded && level > 0)
            {
                LocationChecks.locationNeedsChecked = true;
                LocationChecks.prestigeLevel = level;

            }

            int accessoryLevel = 50;
            Plugin.Logger.LogInfo("Prestige Unlock " + accessoryLevel + " accessories");
            AccessoryDefinition[] allAccessoryDefinitions = AccessoryDefinition.AllAccessoryDefinitions;
            foreach (AccessoryDefinition accessoryDefinition in allAccessoryDefinitions)
            {
                if (accessoryDefinition.prestigeUnlockLevel >= 0 && accessoryDefinition.prestigeUnlockLevel <= accessoryLevel && !__instance.unlockedAccessories.Contains(accessoryDefinition))
                {
                    __instance.unlockedAccessories.Add(accessoryDefinition);
                    if (accessoryDefinition.prestigeUnlockLevel > 0)
                    {
                        __instance.newAccessories.Add(accessoryDefinition);
                    }
                }
            }
            return false;
        }


    }

    [HarmonyPatch(typeof(PlayerProgress), "ApplyPatternsForRelationshipLevel")]
    public class StopUnlockRelationships
    {
        [HarmonyPrefix]
        public static bool OverrideRelationshipUnlocks(CharacterDefinition character, int level)
        {
            if (UnlockItems.isLoaded)
            {
                LocationChecks.RelationshipLocationCheck(character.GetName(), level);
            }
            Plugin.Logger.LogInfo("Skipped Relationship unlocks!");

            return false;
        }
    }

    // Level-up popups list nothing, so no unlock showcase plays
    [HarmonyPatch(typeof(PlayerProgress), nameof(PlayerProgress.FabricsUnlockedBetween))]
    public class HideReputationFabricUnlocks
    {
        [HarmonyPrefix]
        public static bool ReturnNoFabrics(ref List<Fabric> __result)
        {
            __result = new List<Fabric>();
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerProgress), nameof(PlayerProgress.AccessoriesUnlockedBetween))]
    public class HideReputationAccessoryUnlocks
    {
        [HarmonyPrefix]
        public static bool ReturnNoAccessories(ref List<AccessoryDefinition> __result)
        {
            __result = new List<AccessoryDefinition>();
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerProgress), nameof(PlayerProgress.PatternsUnlockedBetween))]
    public class HideFriendshipPatternUnlocks
    {
        [HarmonyPrefix]
        public static bool ReturnNoPatterns(ref List<GarmentComponent> __result)
        {
            __result = new List<GarmentComponent>();
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerProgress), "ApplyStartingUnlocks")]
    public class StopStarterPatternUnlocks
    {
        [HarmonyPrefix]
        public static bool OverrideApplyStartingUnlocks()
        {
            Plugin.Logger.LogInfo("Skipped Apply Starting!");

            return false;
        }
    }
}
