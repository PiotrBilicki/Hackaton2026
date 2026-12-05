using UnityEngine;
using UnityEngine.Events;

[CreateAssetMenu(fileName = "SoundBroadcastSO", menuName = "Scriptable Objects/SoundBroadcastSO")]
public class SoundBroadcastSO : ScriptableObject
{
    public UnityAction<Audio> eventBroadcast;

    public void broadcastEvent(Audio audio)
    {
        eventBroadcast?.Invoke(audio);
    }
}
