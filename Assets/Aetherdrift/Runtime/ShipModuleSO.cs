using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    [CreateAssetMenu(menuName = "Aetherdrift/Ship Module")]
    public sealed class ShipModuleSO : ScriptableObject { public ShipModuleDef Definition = new ShipModuleDef(); }
}
