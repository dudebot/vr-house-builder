using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

/// The smallest thing that proves the whole chain works. Replace it.
public class HelloWorld : UdonSharpBehaviour
{
    public int presses;

    public override void Interact()
    {
        presses++;
        Debug.Log("[World] pressed by " + (Networking.LocalPlayer.IsUserInVR() ? "a VR" : "a desktop") + " player");
    }
}
