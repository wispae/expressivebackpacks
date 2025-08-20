using expressivebackpacks.Content;
using HarmonyLib;
using System.Linq;
using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.API.Util;
using Vintagestory.GameContent;

namespace expressivebackpacks
{
    public class expressivebackpacksModSystem : ModSystem
    {
        private Harmony _harmonyInstance;

        public override void Start(ICoreAPI api)
        {
            RegisterCollectibleBehaviors(api);

#if DEBUG
            Harmony.DEBUG = true;
#endif
            _harmonyInstance = new Harmony(Mod.Info.ModID);
            _harmonyInstance.PatchCategory("ExpressiveBackpacks_HeldBagPatches");

            if (Harmony.GetPatchInfo(typeof(CollectibleObject).GetMethod(nameof(CollectibleObject.GetLightHsv))) == null)
            {
                _harmonyInstance.PatchCategory("ExpressiveBackpacks_LightFromBehaviorsPatches");
            }
            if (Harmony.GetPatchInfo(typeof(EntityPlayer).GetProperty(nameof(EntityPlayer.LightHsv)).GetGetMethod()) == null)
            {
                _harmonyInstance.PatchCategory("ExpressiveBackpacks_EntityLightFromBackpackPatches");
            }
        }

        public void RegisterCollectibleBehaviors(ICoreAPI api)
        {
            api.RegisterCollectibleBehaviorClass("ExpressiveBackpacks.LightFromAttributesBehavior", typeof(LightFromAttributesBehavior));
        }

        public override void Dispose()
        {
            base.Dispose();
            _harmonyInstance?.UnpatchAll(Mod.Info.ModID);
        }
    }
}
