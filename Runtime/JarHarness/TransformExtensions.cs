using UnityEngine;

namespace Velum.JarHarness
{
    internal static class TransformExtensions
    {
        public static Transform FindDeepChild(this Transform parent, string name)
        {
            if (parent == null) return null;
            if (parent.name == name) return parent;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform r = parent.GetChild(i).FindDeepChild(name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
