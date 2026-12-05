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
        
        soundDictionary = new Dictionary<string, List<AudioClip>>(System.StringComparer.OrdinalIgnoreCase);
        if (soundEffects == null) return;

        foreach (SoundEffect effect in soundEffects)
        {
            if (string.IsNullOrWhiteSpace(effect.name)) 
                continue;

            soundDictionary[effect.name.Trim()] = effect.audioClips; 
        }
    }

    public AudioClip GetRandomClip(string name)
    {
        if (soundDictionary == null || string.IsNullOrWhiteSpace(name)) return null;

        if (soundDictionary.TryGetValue(name.Trim(), out List<AudioClip> audioClips)
            && audioClips != null && audioClips.Count > 0)
        {
            return audioClips[Random.Range(0, audioClips.Count)];
        }
        return null;
    }
}

[System.Serializable]
public struct SoundEffect
{
    public string name;
    public List<AudioClip> audioClips;
}
