using UnityEngine;
using FishNet;

public class DedicatedServerStarter : MonoBehaviour
{
    private void Start()
    {
#if UNITY_SERVER
        InstanceFinder.NetworkManager.ServerManager.StartConnection();
        Debug.Log("Dedicated Server Started");
#endif
    }
}
