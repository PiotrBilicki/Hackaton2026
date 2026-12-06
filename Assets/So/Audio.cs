using UnityEngine;

[CreateAssetMenu(fileName = "Audio", menuName = "Scriptable Objects/Audio")]
public class Audio : ScriptableObject
{
    [Header("Audio")]
    [SerializeField] private AudioClip clip;

    
    [SerializeField] private float volume = 1f;

    public AudioClip Clip => clip;
    public float Volume => volume;
}
