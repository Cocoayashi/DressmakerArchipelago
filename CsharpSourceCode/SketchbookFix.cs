using Framework;
using HarmonyLib;
using System.Reflection;

namespace DressmakerArchipelago
{
    // A fresh AP save starts with no patterns unlocked
    [HarmonyPatch(typeof(Sketchbook), "RecreateTexture")]
    public static class SkipEmptySketchbookTexture
    {
        [HarmonyPrefix]
        public static bool SkipWithoutPatterns(BodiceDefinition ____selectedBodice, SkirtDefinition ____selectedSkirt,
            CollarDefinition ____selectedCollar)
        {
            if (____selectedBodice == null || ____selectedSkirt == null) return false;
            if (____selectedBodice.UsesCollars && ____selectedCollar == null) return false;
            return true;
        }
    }

    internal static class SketchbookRefresher
    {
        private static readonly MethodInfo recreateTexture = AccessTools.Method(typeof(Sketchbook), "RecreateTexture");

        internal static void Refresh()
        {
            if (!SingletonBehaviour<Sketchbook>.HasInstance) return;
            Sketchbook sketchbook = SingletonBehaviour<Sketchbook>.Instance;
            try
            {
                sketchbook.PopulateData();
                recreateTexture.Invoke(sketchbook, null);
                // Off screen, UpdateDisplay can switch away from the dress page
                if (ProgressLabel.currentScene == GameManager.Scene.Sketchbook)
                {
                    sketchbook.UpdateDisplay();
                }
            }
            catch (System.Exception ex)
            {
                Plugin.Logger.LogWarning("Sketchbook refresh failed: " + (ex.InnerException ?? ex).Message);
            }
        }
    }
}
