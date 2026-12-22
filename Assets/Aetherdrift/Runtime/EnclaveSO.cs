using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    [CreateAssetMenu(menuName = "Aetherdrift/Enclave")]
    public sealed class EnclaveSO : ScriptableObject { public EnclaveDef Definition = new EnclaveDef(); }
}
