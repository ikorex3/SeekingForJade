using UnityEngine;

namespace SeekingForJade.Audio
{
    /// <summary>
    /// Manages the cozy ambient mountain-valley bazaar soundscape with zero per-frame allocations.
    /// </summary>
    public class BazaarSoundscape : MonoBehaviour
    {
        [Header("Ambient Soundscape")]
        [SerializeField] private AudioSource ambientSource;
        [SerializeField] private AudioClip valleyAmbienceLoop;
        [SerializeField, Range(0f, 1f)] private float baseVolume = 0.18f;
        [SerializeField] private float breezeCycleSpeed = 0.22f;
        [SerializeField] private float breezeDepth = 0.04f;

        private void Awake()
        {
            if (ambientSource == null)
            {
                ambientSource = GetComponent<AudioSource>();
            }

            if (ambientSource == null)
            {
                ambientSource = gameObject.AddComponent<AudioSource>();
            }

            ConfigureSource();
        }

        private void Start()
        {
            if (ambientSource != null && ambientSource.clip != null && !ambientSource.isPlaying)
            {
                ambientSource.Play();
            }
        }

        private void Update()
        {
            if (ambientSource == null || !ambientSource.isPlaying) return;

            float swell = Mathf.Sin(Time.time * breezeCycleSpeed) * breezeDepth;
            ambientSource.volume = Mathf.Clamp01((baseVolume + swell) * SeekingForJade.Core.GameSettingsManager.AmbientVolume);
        }

        private void ConfigureSource()
        {
            if (ambientSource == null) return;

            ambientSource.spatialBlend = 0f;
            ambientSource.loop = true;
            ambientSource.playOnAwake = true;
            ambientSource.volume = baseVolume;

            if (valleyAmbienceLoop != null && ambientSource.clip == null)
            {
                ambientSource.clip = valleyAmbienceLoop;
            }
        }
    }
}
