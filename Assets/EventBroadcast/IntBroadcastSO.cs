using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(fileName = "IntBroadcastSO", menuName = "Scriptable Objects/IntBroadcastSO")]
public class IntBroadcastSO : ScriptableObject
{
    public UnityAction<long> eventBroadcast;

    public void broadcastEvent(long value)
    {
        eventBroadcast?.Invoke(value);
    }
}
