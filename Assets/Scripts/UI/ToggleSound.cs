using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Toggle))]
[RequireComponent(typeof(AudioSource))]
public class ToggleSound : MonoBehaviour, IPointerClickHandler
{
    [Tooltip("Звук переключения. Назначь в инспекторе, иначе молчит.")]
    [SerializeField] private AudioClip clip;

    [Tooltip("Громкость клика (0..1).")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.7f;

    [Tooltip("Уважать настройку SFX из сейва. Сними галку, если звук должен играть всегда.")]
    [SerializeField] private bool respectSfxSetting = true;

    private AudioSource source;
    private Toggle toggle;

    private void Awake()
    {
        toggle = GetComponent<Toggle>();
        source = GetComponent<AudioSource>();

        if (volume <= 0f)
            volume = 0.7f;

        source.playOnAwake = false;
        source.spatialBlend = 0f;   // 2D, без затухания от расстояния
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (toggle != null && !toggle.interactable)
            return;

        if (respectSfxSetting && !IsSfxEnabled())
            return;

        if (clip != null && source != null)
            source.PlayOneShot(clip, volume);
    }

    private static bool IsSfxEnabled()
    {
        if (!SaveService.IsLoaded || SaveService.Data == null)
            return true;

        return SaveService.Data.sfxEnabled;
    }
}