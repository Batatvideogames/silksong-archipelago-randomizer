using System;
using System.Collections.Generic;

namespace SilksongRandomizer
{
    [Serializable]
    public sealed class StandaloneItemGrant
    {
        public string name;
        public long item;
        public int flags;
    }

    public partial class SaveState
    {
        public List<StandaloneItemGrant> standaloneItemGrants = new List<StandaloneItemGrant>();
    }
}
