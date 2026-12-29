using UnityEngine;

// The visual marker lives on the root, never as an extra child in the production queue.
[DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
public sealed class IllustratedCard : MonoBehaviour
{
    // Retained for compatibility with the serialized prefab data. A stack
    // always uses its original face and never swaps the texture or ribbon.
    [HideInInspector] public Sprite stackRibbon;
    [HideInInspector] public Texture2D coveredFace;
}
