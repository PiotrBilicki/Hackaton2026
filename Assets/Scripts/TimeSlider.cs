using UnityEngine;
using UnityEngine.Rendering.Universal;

public class TimeSlider : MonoBehaviour
{
    [SerializeField] IntBroadcastSO timeChanged;


    long tickStart = 0;
    long timeOfLife = 200;

    public RectTransform sliderMain;
    public RectTransform sliderChild;


    private void OnEnable()
    {
        if (timeChanged != null)
        {
            timeChanged.eventBroadcast += updateTime;
        }

    }

    private void OnDisable()
    {
        if (timeChanged != null)
        {
            timeChanged.eventBroadcast -= updateTime;
        }
    }

    void updateTime(long value)
    {
        long duration = timeOfLife - tickStart;
        float percent = 1f;

        if (duration > 0)
        {
            double difference = (double)(timeOfLife - value) / duration;
            percent = Mathf.Clamp01((float)difference);
        }
        else if (value >= timeOfLife)
        {
            percent = 0f;
        }
        else
        {
            percent = 1f;
        }


        float targetWidth = sliderMain.rect.height * percent;
        sliderChild.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, targetWidth);
    }
}
