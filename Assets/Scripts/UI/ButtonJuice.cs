using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class ButtonJuice : MonoBehaviour
{
    [SerializeField] private float punchScale = 1.08f;
    [SerializeField] private float duration = 0.09f;

    [Header("Fallback Audio (если JuiceManager недоступен)")]
    [SerializeField] private AudioClip clickClip;
    [SerializeField] private AudioSource audioSource;

    [Header("Wait-for-audio (только для кнопок с Action)")]
    [Tooltip("Жёсткий потолок ожидания звука, сек. Режет аномально длинные клипы,")]
    [SerializeField] private float maxAudioWait = 0.35f;
    [Tooltip("Малый запас после окончания клипа, сек (на случай хвоста реверба).")]
    [SerializeField] private float audioWaitPadding = 0.02f;

    private Vector3 originalScale;
    private Coroutine routine;
    private Button button;

    private Action pendingAction;
    private Coroutine actionRoutine;

    private void Awake()
    {
        button = GetComponent<Button>();
        originalScale = transform.localScale;

        if (maxAudioWait <= 0f)
            maxAudioWait = 0.35f;

        if (audioWaitPadding < 0f)
            audioWaitPadding = 0f;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        if (button != null)
            button.onClick.AddListener(PlayPunch);
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(PlayPunch);
    }

    private void OnDisable()
    {
        if (routine != null)
        {
            StopCoroutine(routine);
            routine = null;
        }

        if (actionRoutine != null)
        {
            StopCoroutine(actionRoutine);
            actionRoutine = null;
        }

        transform.localScale = originalScale;
    }

    public void SetAction(Action action)
    {
        pendingAction = action;

        if (action != null && button != null && button.onClick.GetPersistentEventCount() > 0)
        {
            Debug.LogWarning(
                "ButtonJuice на '" + gameObject.name + "': задан Action, но в onClick " +
                "ещё есть persistent-слушатели из инспектора. Очисти onClick этой кнопки, " +
                "иначе действие выполнится дважды (сразу + после звука).", this);
        }
    }

    public void PlayPunch()
    {
        float clipLength = PlayClickSound();

        if (gameObject.activeInHierarchy)
        {
            if (routine != null)
                StopCoroutine(routine);

            routine = StartCoroutine(PunchRoutine());
        }

        if (pendingAction != null)
        {
            if (actionRoutine != null)
                StopCoroutine(actionRoutine);

            actionRoutine = StartCoroutine(RunActionAfterSound(clipLength));
        }
    }

    public void SetBaseScale(Vector3 baseScale)
    {
        originalScale = baseScale;

        if (routine == null)
            transform.localScale = originalScale;
    }
   private float PlayClickSound()
    {
        if (JuiceManager.Instance != null)
            return JuiceManager.Instance.PlayUiClickAndGetLength();

        if (clickClip != null && audioSource != null
            && gameObject.activeInHierarchy && IsSfxEnabled())
        {
            audioSource.pitch = UnityEngine.Random.Range(0.95f, 1.06f);
            audioSource.volume = 0.7f;
            audioSource.PlayOneShot(clickClip);
            return clickClip.length;
        }

        return 0f;
    }

    private IEnumerator RunActionAfterSound(float clipLength)
    {
        float wait = 0f;

        if (clipLength > 0.001f)
        {
            wait = Mathf.Min(clipLength, maxAudioWait) + Mathf.Max(0f, audioWaitPadding);
        }

        if (wait > 0f)
        {
            float t = 0f;

            while (t < wait)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        actionRoutine = null;

        Action action = pendingAction;
        if (action != null)
            action.Invoke();
    }

    private IEnumerator PunchRoutine()
    {
        float timer = 0f;
        Vector3 targetScale = originalScale * punchScale;

        while (timer < duration)
        {
            timer += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(timer / duration);
            float wave = Mathf.Sin(t * Mathf.PI);

            transform.localScale = Vector3.Lerp(originalScale, targetScale, wave);

            yield return null;
        }

        transform.localScale = originalScale;
        routine = null;
    }

    private bool IsSfxEnabled()
    {
        if (!SaveService.IsLoaded || SaveService.Data == null)
            return true;

        return SaveService.Data.sfxEnabled;
    }
}