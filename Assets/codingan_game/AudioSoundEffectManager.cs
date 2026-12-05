using System.Collections.Generic;
using UnityEngine;

public class AudioSoundEffectManager : MonoBehaviour
{
    [SerializeField] private SoundEffect[] soundEffects;
    private Dictionary<string, List<AudioClip>> soundDictionary;

    private void Awake()
    {
        InitializeDictionary();
    }

    private void InitializeDictionary()
    {
        soundDictionary = new Dictionary<string, List<AudioClip>>();
        foreach (SoundEffect effect in soundEffects)
        {
            soundDictionary[effect.name] = effect.audioClips;
        }
    }

    public AudioClip GetRandomClip(string name)
    {
        if (soundDictionary.TryGetValue(name, out List<AudioClip> audioClips)
            && audioClips != null && audioClips.Count > 0)
        {
            return audioClips[Random.Range(0, audioClips.Count)];
        }
        return null;
    }
}   // ← class closed here

[System.Serializable]
public struct SoundEffect
{
    public string name;
    public List<AudioClip> audioClips;
}