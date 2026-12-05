using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(fileName = "VoidBroadcastSO", menuName = "Scriptable Objects/VoidBroadcastSO")]
public class VoidBroadcastSO : ScriptableObject
{
    public UnityAction eventBroadcast;

    public void broadcastEvent()
    {
        eventBroadcast?.Invoke();
    }
}
