using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace expressivebackpacks.Model
{
    public class BackpackDisplayProps
    {
        public string Slot { get; set; } = "";
        public Dictionary<string, Dictionary<string, string>> CodesByBackpackType { get; set; } = new();
        public int Priority { get; set; } = 100;
        public bool CopyCollectibleAttributes { get; set; } = false;
        public Dictionary<string, string> SourceAndDestinationPaths { get; set; } = null;
    }
}
