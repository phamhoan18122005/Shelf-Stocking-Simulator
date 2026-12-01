using UnityEditor;
using UnityEngine;

namespace Cdm.Figma.UI.Editor
{
    public static class FigmaDesignDropHandler
    {
        [UnityEditor.Callbacks.OnOpenAsset(0)]
        public static bool OnOpenFigmaDesign(int instanceID, int line)
        {
            return false;
        }
    }
}