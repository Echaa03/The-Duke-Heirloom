using UnityEngine;
using UnityEngine.UI;

public class SoundEffectManager : MonoBehaviour
{
    private static SoundEffectManager instance;

    private static AudioSource audioSource;
    private static AudioSoundEffectManager library;

    [SerializeField] private Slider sfxSlider;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            audioSource = GetComponent<AudioSource>();
            library = GetComponent<AudioSoundEffectManager>();

            if (audioSource == null)
                Debug.LogError("SoundEffectManager: no AudioSource on " + gameObject.name);
            if (library == null)
                Debug.LogError("SoundEffectManager: no AudioSoundEffectManager on " + gameObject.name);

            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (sfxSlider != null)
        {
            sfxSlider.onValueChanged.AddListener(SetVolume);
        }
    }

    public static void Play(string soundName)
    {
        if (instance == null || audioSource == null || library == null)
        {
            Debug.LogWarning("SoundEffectManager: not set up in this scene, can't play '" + soundName + "'");


            return;
        }

        AudioClip audioClip = library.GetRandomClip(soundName);
        if (audioClip == null)
        {
            Debug.LogWarning("SoundEffectManager: no clip found for '" + soundName + "'. Check the name in AudioSoundEffectManager.");

            return;
        }

        audioSource.PlayOneShot(audioClip);
    }

    public static void SetVolume(float volume)
    {
        if (audioSource != null)
        {
            audioSource.volume = volume;
        }
    }
}
