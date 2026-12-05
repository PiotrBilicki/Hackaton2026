using UnityEngine;

public class TimeSlider : MonoBehaviour
{
    IntBroadcastSO timeChanged;

    private void OnEnable()
    {
        if (timeChanged != null)
        {
            timeChanged.eventBroadcast += updateTime;
        }

    }

    void updateTime(int value)
    {
        if (timeChanged != null)
        {
            timeChanged.eventBroadcast -= updateTime;
        }

    }
}
