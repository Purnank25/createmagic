#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using Swordigo.Core;

namespace Swordigo.EditorTools
{
    public static class SwordigoSetupMenu
    {
        [MenuItem("Swordigo/Play Swordigo (Auto-Setup)")]
        public static void PlaySwordigo()
        {
            if (Object.FindAnyObjectByType<SwordigoBootstrap>() == null)
            {
                var root = new GameObject("SwordigoGameRoot");
                root.AddComponent<SwordigoBootstrap>();
            }
            EditorApplication.isPlaying = true;
        }
    }
}
#endif
