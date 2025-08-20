using expressivebackpacks.Content;
using expressivebackpacks.Model;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;
using Vintagestory.Common;
using Vintagestory.GameContent;

namespace expressivebackpacks.Patches
{
    [HarmonyPatch(typeof(CollectibleBehaviorHeldBag))]
    [HarmonyPatchCategory("ExpressiveBackpacks_HeldBagPatches")]
    public class HeldBagPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(CollectibleBehaviorHeldBag.Store))]
        public static void SetAttributesFromContentPostFix(CollectibleBehaviorHeldBag __instance, ItemStack bagstack, ItemSlotBagContent slot)
        {
            InventoryPlayerBackPacks backpack = slot.Inventory as InventoryPlayerBackPacks;
            ItemStack[] contents = __instance.GetContents(bagstack, slot.Inventory.Api.World);
            if (backpack == null) return;

            string backpackType = __instance.collObj.Attributes["backpacktype"]?.AsString("normal") ?? "normal";

            Dictionary<string, BackpackDisplayProps> propsBySlot = new();
            Dictionary<string, string> copiedAttributes = new();
            BackpackDisplayProps props;
            byte[] maxLight = new byte[3] { 0, 0, 0 };

            foreach (var item in contents)
            {
                if (item == null || item.StackSize == 0 || item.Collectible == null) continue;
                if (!item.Collectible.Attributes.KeyExists("backpackdisplayprops")) continue;

                props = item.Collectible.Attributes["backpackdisplayprops"].AsObject<BackpackDisplayProps>();
                if (props == null) continue;

                if (props.CodesByBackpackType.Count == 0 || string.IsNullOrEmpty(props.Slot)) continue;
                if (!propsBySlot.ContainsKey(props.Slot))
                {
                    propsBySlot.Add(props.Slot, props);
                    CopyAttributesFromStack(copiedAttributes, item, props);
                }
                else
                {
                    if (propsBySlot[props.Slot].Priority >= props.Priority)
                    {
                        propsBySlot[props.Slot] = props;
                        CopyAttributesFromStack(copiedAttributes, item, props);
                    }
                }

                maxLight = GetMaxLightIntensity(maxLight, item.Collectible.LightHsv);
            }

            if (maxLight[0] == 0 && maxLight[1] == 0 && maxLight[2] == 0)
            {
                bagstack.Attributes.RemoveAttribute("bplightintensity");
            }
            else
            {
                bagstack.Attributes.SetBytes("bplightintensity", maxLight);
            }

            SetAttributesFromProps(copiedAttributes, propsBySlot, bagstack, backpack, backpackType);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static byte[] GetMaxLightIntensity(byte[] highest, byte[] incoming)
        {
            if (incoming == null) return highest;
            highest[0] = highest[0] > incoming[0] ? highest[0] : incoming[0];
            highest[1] = highest[1] > incoming[1] ? highest[1] : incoming[1];
            highest[2] = highest[2] > incoming[2] ? highest[2] : incoming[2];

            return highest;
        }

        public static void SetAttributesFromProps(Dictionary<string, string> copiedAttributes, Dictionary<string, BackpackDisplayProps> propsBySlot, ItemStack bagstack, InventoryPlayerBackPacks backpack, string backpackType)
        {
            ITreeAttribute attrs = bagstack.Attributes.GetOrAddTreeAttribute("types");
            List<string> slotCodes;
            if (bagstack.Collectible.Attributes.KeyExists("visiblebackpackslotcodes"))
            {
                slotCodes = bagstack.Collectible.Attributes["visiblebackpackslotcodes"].AsObject<List<string>>(new());
            }
            else
            {
                slotCodes = new();
            }

            foreach (var attr in attrs)
            {
                if (slotCodes.Contains(attr.Key)) continue;
                attrs.RemoveAttribute(attr.Key);
            }

            foreach (string code in slotCodes)
            {
                attrs.SetString(code, "none");
            }

            foreach (var entry in copiedAttributes)
            {
                attrs.SetString(entry.Key, entry.Value);
            }

            Dictionary<string, string> codes;
            foreach (var entry in propsBySlot)
            {
                if (entry.Value.CodesByBackpackType.TryGetValue(backpackType, out codes))
                {
                    foreach (var code in codes)
                    {
                        attrs.SetString(code.Key, code.Value);
                    }
                }
            }

            foreach (var entry in copiedAttributes)
            {
                attrs.SetString(entry.Key, entry.Value);
            }

            if (backpack.Owner != null)
            {
                backpack.Owner.MarkShapeModified();
            }
        }

        public static void CopyAttributesFromStack(Dictionary<string, string> attributes, ItemStack stack, BackpackDisplayProps props)
        {
            if (!props.CopyCollectibleAttributes || props.SourceAndDestinationPaths == null) return;

            foreach (var entry in props.SourceAndDestinationPaths)
            {
                if (!stack.Attributes.HasAttribute(entry.Key)) continue;

                // whack ass special case for lanterns
                if (stack.Block != null && stack.Block is BlockLantern && entry.Key == "lining")
                {
                    if (stack.Attributes.GetAsString(entry.Key, "plain") == "plain")
                    {
                        attributes[entry.Value] = stack.Attributes.GetAsString("material", "copper");
                    }
                    else
                    {
                        attributes[entry.Value] = "lining-" + stack.Attributes.GetAsString(entry.Key, "");
                    }
                    continue;
                }

                attributes[entry.Value] = stack.Attributes.GetAsString(entry.Key, "");
            }
        }
    }

    [HarmonyPatch(typeof(CollectibleObject))]
    [HarmonyPatchCategory("ExpressiveBackpacks_LightFromBehaviorsPatches")]
    public class CollectibleObjectPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(CollectibleObject.GetLightHsv))]
        public static byte[] GetLightHsvFromBehaviorsPostFix(byte[] __result, CollectibleObject __instance, ItemStack stack)
        {
            var lightBehavior = __instance.GetCollectibleInterface<ILightProviderBehavior>();
            if (lightBehavior == null) return __result;

            ThreeBytes extraLight;
            if (stack == null)
            {
                extraLight = lightBehavior.GetLightHsv();
            }
            else
            {
                extraLight = lightBehavior.GetLightHsv(stack);
            }

            extraLight[0] = __result[0] > extraLight[0] ? __result[0] : extraLight[0];
            extraLight[1] = __result[1] > extraLight[1] ? __result[1] : extraLight[1];
            extraLight[2] = __result[2] > extraLight[2] ? __result[2] : extraLight[2];
            return extraLight;
        }
    }

    [HarmonyPatch(typeof(EntityPlayer))]
    [HarmonyPatchCategory("ExpressiveBackpacks_EntityLightFromBackpackPatches")]
    public class EntityPlayerPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(EntityPlayer.LightHsv), MethodType.Getter)]
        public static byte[] GetLightHsvFromBackpackPostFix(byte[] __result, EntityPlayer __instance)
        {
            byte[] lightOut = null;
            byte[] tmp;
            __instance.WalkInventory(s =>
            {
                if (s is not ItemSlotBackpack) return true;
                if (s.Itemstack == null || s.Empty) return true;

                tmp = s.Itemstack.Collectible.GetLightHsv(__instance.World.BlockAccessor, null, s.Itemstack);
                if (tmp != null) lightOut = tmp;
                return true;
            });

            if (lightOut == null) return __result;

            if (__result == null)
            {
                return lightOut;
            }

            lightOut[0] = __result[0] > lightOut[0] ? __result[0] : lightOut[0];
            lightOut[1] = __result[1] > lightOut[1] ? __result[1] : lightOut[1];
            lightOut[2] = __result[2] > lightOut[2] ? __result[2] : lightOut[2];

            return lightOut;
        }
    }
}
