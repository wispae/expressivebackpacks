using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace expressivebackpacks.Content
{
    public interface ILightProviderBehavior
    {
        public ThreeBytes GetLightHsv();
        public ThreeBytes GetLightHsv(ItemStack stack);
    }

    public class LightFromAttributesBehavior : CollectibleBehavior, ILightProviderBehavior
    {
        public LightFromAttributesBehavior(CollectibleObject collObj) : base(collObj)
        {

        }

        public ThreeBytes GetLightHsv()
        {
            return new byte[3];
        }

        public ThreeBytes GetLightHsv(ItemStack stack)
        {
            ThreeBytes lightOut = stack.Collectible.LightHsv;
            ThreeBytes stackLight = stack.Attributes.GetBytes("bplightintensity", new byte[3]);

            stackLight[0] = lightOut[0] > stackLight[0] ? lightOut[0] : stackLight[0];
            stackLight[1] = lightOut[1] > stackLight[1] ? lightOut[1] : stackLight[1];
            stackLight[2] = lightOut[2] > stackLight[2] ? lightOut[2] : stackLight[2];

            return stackLight;
        }
    }
}
