using System.Collections;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    [SerializeField] int tickFromStart = 0;
    [SerializeField] IntBroadcastSO onTick;

    private IEnumerator TickSystem()
    {
        while (true)
        {
            yield return new WaitForSeconds(0.2f);
            ++tickFromStart;
            onTick.broadcastEvent(tickFromStart);
        }
    }

    private void OnEnable()
    {
        StartCoroutine(TickSystem());
    }
}
