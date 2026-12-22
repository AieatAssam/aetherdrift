using System.Collections.Generic;
using System.Linq;
using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    [CreateAssetMenu(menuName = "Aetherdrift/Chapter")]
    public sealed class ChapterSO : ScriptableObject
    {
        public Balance Balance = new Balance();
        public List<SectorNodeSO> Nodes = new List<SectorNodeSO>();
        public List<ShipModuleSO> Modules = new List<ShipModuleSO>();
        public EnclaveSO Enclave;
        public List<ChapterEventSO> Events = new List<ChapterEventSO>();

        public ChapterDefinition Build() => new ChapterDefinition
        {
            Balance = Balance,
            Nodes = Nodes.Select(n => n.Definition).ToList(),
            Modules = Modules.Select(m => m.Definition).ToList(),
            Enclave = Enclave.Definition,
            Events = Events.Select(e => e.Definition).ToList()
        };
    }
}
