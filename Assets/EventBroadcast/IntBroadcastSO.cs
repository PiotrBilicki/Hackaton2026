using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(fileName = "IntBroadcastSO", menuName = "Scriptable Objects/IntBroadcastSO")]
public class IntBroadcastSO : ScriptableObject
{
    public UnityAction<int> eventBroadcast;

    public void broadcastEvent(int value)
    {
        eventBroadcast?.Invoke(value);
    }
}
