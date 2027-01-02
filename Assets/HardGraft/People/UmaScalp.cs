using HardGraft.Game.Look;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// The hair's own shadow on the head under it: the skin between the strands is never bare. Each of our haircuts has one picture
    /// for the face and one for the scalp (HairMaker), laid on as the recipe's put together, whichever build the head's baked to.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UmaScalp : MonoBehaviour
    {
        Color colour; bool listening;

        public static void On(DynamicCharacterAvatar v, Color root)
        {
            if (!v.TryGetComponent<UmaScalp>(out var i)) i = v.gameObject.AddComponent<UmaScalp>();
            i.colour = root; if (i.listening) return; i.listening = true;
            if (v.RecipeUpdated == null) v.RecipeUpdated = new UMADataEvent(); v.RecipeUpdated.AddListener(i.Lay);
        }

        void Lay(UMAData d)
        {
            if (d == null || d.umaRecipe == null || d.umaRecipe.slotDataList == null) return; string cut = null;
            foreach (var s in d.umaRecipe.slotDataList) if (s != null && s.asset != null && s.slotName.StartsWith("hg_hair_")) cut = s.slotName.Replace("_slot", "");
            if (cut == null) return;
            foreach (var s in d.umaRecipe.slotDataList)
            {
                if (s == null || s.asset == null || s.OverlayCount == 0) continue;
                string part = s.slotName.StartsWith("UMA30_Body_UDIM1001") ? "_face" : s.slotName.StartsWith("UMA30_Body_UDIM1003") ? "_back" : null; if (part == null) continue;
                var asset = UMAAssetIndexer.Instance.GetAsset<OverlayDataAsset>(cut + part); if (asset == null) continue;
                s.AddOverlay(new OverlayData(asset) { colorData = UmaLook.Dye(colour) });
            }
        }
    }
}
