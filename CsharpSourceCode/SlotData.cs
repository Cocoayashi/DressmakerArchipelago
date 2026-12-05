using Newtonsoft.Json.Linq;
using System.Collections.Generic;

namespace DressmakerArchipelago
{
    internal static class SlotData
    {
        internal static int goalChoice = -1;
        internal static int goalPercentage;
        internal static bool fabricsanity;
        internal static int goldAmount;
        internal static Dictionary<string, List<string>> fabricBundles = new Dictionary<string, List<string>>();

        // False means the seed came from an outdated apworld
        internal static bool Load(Dictionary<string, object> slotData)
        {
            if (!TryReadInt(slotData, "goal_choice", out goalChoice)
                || !TryReadInt(slotData, "goal_percentage", out goalPercentage)
                || !TryReadInt(slotData, "fabricsanity", out int fabricsanityValue)
                || !TryReadInt(slotData, "gold_amount", out goldAmount)
                || !TryReadBundles(slotData, out fabricBundles))
            {
                return false;
            }
            fabricsanity = fabricsanityValue != 0;

            Plugin.Logger.LogInfo($"Slot data: goal {goalChoice} ({goalPercentage}%), fabricsanity {fabricsanity}, " +
                                  $"{goldAmount} gold per Gold, {fabricBundles.Count} fabric bundles");
            return true;
        }

        private static bool TryReadInt(Dictionary<string, object> slotData, string key, out int result)
        {
            result = 0;
            if (slotData == null || !slotData.TryGetValue(key, out object value) || value == null)
            {
                Plugin.Logger.LogError("Slot data is missing " + key);
                return false;
            }
            if (!int.TryParse(value.ToString(), out result))
            {
                Plugin.Logger.LogError($"Slot data {key} is not a number: {value}");
                return false;
            }
            return true;
        }

        private static bool TryReadBundles(Dictionary<string, object> slotData, out Dictionary<string, List<string>> bundles)
        {
            bundles = new Dictionary<string, List<string>>();
            if (slotData == null || !slotData.TryGetValue("fabric_bundles", out object value) || value == null)
            {
                Plugin.Logger.LogError("Slot data is missing fabric_bundles");
                return false;
            }
            JToken token = value as JToken ?? JToken.FromObject(value);
            bundles = token.ToObject<Dictionary<string, List<string>>>() ?? bundles;
            return true;
        }
    }
}
