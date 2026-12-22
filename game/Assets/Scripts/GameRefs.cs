using UnityEngine;
namespace JoesTowing
{
    /// Serialized references that must survive build stripping.
    public class GameRefs : ScriptableObject { public Font fat, slim, bold; public Texture2DArray lite; public Texture2D leaf, cloud, noise, sky; public Shader[] shaders; }
}
