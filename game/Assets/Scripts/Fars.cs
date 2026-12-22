using System;
using UnityEngine;

namespace JoesTowing
{
    /// The simpler, far-away versions of a model's meshes. The importer makes them (see ModelImport.cs), so nobody has to wait for it while playing.
    public class Fars : MonoBehaviour
    {
        [Serializable] public struct Set { public Mesh near, far, mini; public bool card, soft; }      // card: has cut-out leaves; soft: leafy surface
        public Set[] sets; public Mesh flatFar, flatMini;      // flat: the whole car as one mesh, for parking lots
    }
}
