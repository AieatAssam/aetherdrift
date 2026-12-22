using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    [CreateAssetMenu(menuName = "Aetherdrift/Sector Node")]
    public sealed class SectorNodeSO : ScriptableObject { public SectorNodeDef Definition = new SectorNodeDef(); }
}
