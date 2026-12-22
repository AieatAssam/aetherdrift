using Aetherdrift.Core;
using UnityEngine;

namespace Aetherdrift
{
    [CreateAssetMenu(menuName = "Aetherdrift/Chapter Event")]
    public sealed class ChapterEventSO : ScriptableObject { public ChapterEventDef Definition = new ChapterEventDef(); }
}
