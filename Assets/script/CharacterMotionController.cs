using System;
using System.Collections;
using UnityEngine;

public enum CharacterBaseMotion
{
    Hidden,
    Idle,
    Thinking,
    Listening,
    Speaking
}

public enum CharacterReaction
{
    None,
    Appear,
    Wave,
    Nod,
    Celebrate,
    Encourage,
    FailShake
}

/// <summary>
/// Week 6: 캐릭터 썸네일(120x140) 전용 절차적 애니메이션 및 트윈 컨트롤러.
/// 기본 반복 루프(Base Motion)와 일회성 반응(One-shot Reaction)의 책임을 분리하고,
/// 반응 종료 또는 취소 시 Transform 기준값을 안전하게 복구한다.
/// </summary>
public class CharacterMotionController : MonoBehaviour
{
    [SerializeField] private RectTransform targetRect;

    public CharacterBaseMotion CurrentBaseMotion { get; private set; } = CharacterBaseMotion.Idle;
    public CharacterReaction CurrentReaction { get; private set; } = CharacterReaction.None;

    private Vector2 baseAnchoredPosition;
    private Vector3 baseScale = Vector3.one;
    private Quaternion baseRotation = Quaternion.identity;
    private bool isBaseCaptured = false;

    private Coroutine baseMotionCoroutine;
    private Coroutine reactionCoroutine;

    private void Awake()
    {
        if (targetRect == null)
            targetRect = GetComponent<RectTransform>();

        CaptureBaseTransform();
    }

    public void Initialize(RectTransform target)
    {
        targetRect = target;
        CaptureBaseTransform();
    }

    public void CaptureBaseTransform()
    {
        if (targetRect == null)
            return;

        baseAnchoredPosition = targetRect.anchoredPosition;
        baseScale = targetRect.localScale;
        baseRotation = targetRect.localRotation;
        isBaseCaptured = true;
    }

    public void ResetTransform()
    {
        if (targetRect == null || !isBaseCaptured)
            return;

        targetRect.anchoredPosition = baseAnchoredPosition;
        targetRect.localScale = baseScale;
        targetRect.localRotation = baseRotation;
    }

    public void SetBaseMotion(CharacterBaseMotion motion)
    {
        CurrentBaseMotion = motion;

        if (motion == CharacterBaseMotion.Thinking || motion == CharacterBaseMotion.Listening || motion == CharacterBaseMotion.Hidden)
            StopAllMotion();

        // 일회성 반응이 재생 중이 아니라면 즉시 기본 루프 갱신
        if (CurrentReaction == CharacterReaction.None)
        {
            RestartBaseMotionLoop();
        }
    }

    public void PlayReaction(CharacterReaction reaction, float customDuration = -1f, Action onComplete = null)
    {
        if (reaction == CharacterReaction.None)
            return;

        if (reactionCoroutine != null)
        {
            StopCoroutine(reactionCoroutine);
            reactionCoroutine = null;
        }

        if (baseMotionCoroutine != null)
        {
            StopCoroutine(baseMotionCoroutine);
            baseMotionCoroutine = null;
        }

        ResetTransform();
        CurrentReaction = reaction;

        if (!isActiveAndEnabled || targetRect == null)
        {
            CurrentReaction = CharacterReaction.None;
            RestartBaseMotionLoop();
            onComplete?.Invoke();
            return;
        }

        reactionCoroutine = StartCoroutine(AnimateReactionOnce(reaction, customDuration, onComplete));
    }

    public void StopAllMotion()
    {
        if (reactionCoroutine != null)
        {
            StopCoroutine(reactionCoroutine);
            reactionCoroutine = null;
        }

        if (baseMotionCoroutine != null)
        {
            StopCoroutine(baseMotionCoroutine);
            baseMotionCoroutine = null;
        }

        CurrentReaction = CharacterReaction.None;
        ResetTransform();
    }

    private void RestartBaseMotionLoop()
    {
        if (baseMotionCoroutine != null)
        {
            StopCoroutine(baseMotionCoroutine);
            baseMotionCoroutine = null;
        }

        ResetTransform();

        if (!isActiveAndEnabled || targetRect == null || CurrentBaseMotion == CharacterBaseMotion.Hidden)
            return;

        baseMotionCoroutine = StartCoroutine(AnimateBaseMotionLoop(CurrentBaseMotion));
    }

    private IEnumerator AnimateBaseMotionLoop(CharacterBaseMotion motion)
    {
        float elapsed = 0f;
        while (true)
        {
            elapsed += Time.unscaledDeltaTime;
            ApplyBaseMotionStep(motion, elapsed);
            yield return null;
        }
    }

    private void ApplyBaseMotionStep(CharacterBaseMotion motion, float elapsed)
    {
        CharacterDirector.CrewRole role = CharacterDirector.Instance != null
            ? CharacterDirector.Instance.CurrentRole
            : CharacterDirector.CrewRole.Explorer;

        switch (motion)
        {
            case CharacterBaseMotion.Idle:
                // 역할별 호흡 주기: 탐험대원은 차분하게, 새싹 요정은 통통 튀게, 식물 탐정은 관찰하듯 미세하게
                float idleFreq = role == CharacterDirector.CrewRole.Sprout ? 2.5f : (role == CharacterDirector.CrewRole.Detective ? 1.8f : 2.0f);
                float idleWave = Mathf.Sin(elapsed * idleFreq);
                float idleScale = (role == CharacterDirector.CrewRole.Sprout ? 0.025f : 0.015f) * Mathf.Max(0f, idleWave);
                float idleY = (role == CharacterDirector.CrewRole.Sprout ? 2.5f : 1.5f) * idleWave;

                targetRect.localScale = baseScale * (1f + idleScale);
                targetRect.anchoredPosition = baseAnchoredPosition + Vector2.up * idleY;
                targetRect.localRotation = baseRotation;
                break;

            case CharacterBaseMotion.Thinking:
                // 탐험대원 분석 모션: 좌우로 가볍게 기웃거리며 고심하는 틸트
                float thinkWave = Mathf.Sin(elapsed * 3.0f);
                float thinkRot = thinkWave * 3.5f;
                float thinkY = Mathf.Abs(thinkWave) * 1.5f;

                targetRect.localScale = baseScale;
                targetRect.anchoredPosition = baseAnchoredPosition + Vector2.up * thinkY;
                targetRect.localRotation = baseRotation * Quaternion.Euler(0f, 0f, thinkRot);
                break;

            case CharacterBaseMotion.Listening:
                // 탐험대원 듣기 모션: 아이의 음성에 귀 기울이듯 앞(위)으로 살짝 다가서며 미세하게 반응
                float listenWave = Mathf.Sin(elapsed * 4.0f);
                float listenScale = 0.035f + Mathf.Max(0f, listenWave) * 0.015f;
                float listenRot = listenWave * 1.5f;

                targetRect.localScale = baseScale * (1f + listenScale);
                targetRect.anchoredPosition = baseAnchoredPosition + Vector2.up * 2.5f;
                targetRect.localRotation = baseRotation * Quaternion.Euler(0f, 0f, listenRot);
                break;

            case CharacterBaseMotion.Speaking:
                // 발화 모션: 빠른 입모양/몸동작 리듬
                float speakFreq = role == CharacterDirector.CrewRole.Sprout ? 9.5f : 8.0f;
                float speakWave = Mathf.Sin(elapsed * speakFreq);
                float speakScale = 0.045f * Mathf.Max(0f, speakWave);
                float speakY = 3.5f * speakWave;

                targetRect.localScale = baseScale * (1f + speakScale);
                targetRect.anchoredPosition = baseAnchoredPosition + Vector2.up * speakY;
                targetRect.localRotation = baseRotation;
                break;

            case CharacterBaseMotion.Hidden:
            default:
                ResetTransform();
                break;
        }
    }

    private IEnumerator AnimateReactionOnce(CharacterReaction reaction, float customDuration, Action onComplete)
    {
        float duration = customDuration > 0f ? customDuration : GetDefaultReactionDuration(reaction);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            ApplyReactionStep(reaction, t);
            yield return null;
        }

        ResetTransform();
        CurrentReaction = CharacterReaction.None;
        reactionCoroutine = null;

        RestartBaseMotionLoop();
        onComplete?.Invoke();
    }

    private void ApplyReactionStep(CharacterReaction reaction, float t)
    {
        switch (reaction)
        {
            case CharacterReaction.Appear:
                // 뿅 나타나는 탄성 오버슈트 (0.8 -> 1.08 -> 1.0)
                float scaleOvershoot = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f * (1f - t);
                targetRect.localScale = baseScale * scaleOvershoot;
                targetRect.anchoredPosition = baseAnchoredPosition;
                targetRect.localRotation = baseRotation;
                break;

            case CharacterReaction.Celebrate:
                // 신나서 방방 뛰기: 2회 바운스 점프 및 스쿼시&스트레치
                float jumpPhase = t * Mathf.PI * 4f;
                float jumpY = Mathf.Max(0f, Mathf.Sin(jumpPhase)) * 8f;
                float jumpScaleY = 1f + (jumpY / 8f) * 0.06f;
                float jumpScaleX = 1f - (jumpY / 8f) * 0.04f;

                targetRect.localScale = new Vector3(baseScale.x * jumpScaleX, baseScale.y * jumpScaleY, baseScale.z);
                targetRect.anchoredPosition = baseAnchoredPosition + Vector2.up * jumpY;
                targetRect.localRotation = baseRotation;
                break;

            case CharacterReaction.Wave:
                // 반갑게 손/몸 흔들기: 좌우 틸트 2회 왕복
                float waveRot = Mathf.Sin(t * Mathf.PI * 4f) * 4.5f * (1f - t * 0.3f);
                targetRect.localScale = baseScale;
                targetRect.anchoredPosition = baseAnchoredPosition;
                targetRect.localRotation = baseRotation * Quaternion.Euler(0f, 0f, waveRot);
                break;

            case CharacterReaction.Nod:
                // 끄덕끄덕: 아래로 2회 수직 끄덕임
                float nodY = -Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 4f)) * 5f;
                targetRect.localScale = baseScale;
                targetRect.anchoredPosition = baseAnchoredPosition + Vector2.up * nodY;
                targetRect.localRotation = baseRotation;
                break;

            case CharacterReaction.FailShake:
                // 실패/도리도리: 좌우로 3회 빠르게 흔들림
                float shakeRot = Mathf.Sin(t * Mathf.PI * 6f) * 4.5f * (1f - t);
                targetRect.localScale = baseScale;
                targetRect.anchoredPosition = baseAnchoredPosition;
                targetRect.localRotation = baseRotation * Quaternion.Euler(0f, 0f, shakeRot);
                break;

            case CharacterReaction.Encourage:
                // 격려/안심: 부드러운 앞으로 기울임 및 호흡 1회
                float encWave = Mathf.Sin(t * Mathf.PI);
                float encScale = 1f + encWave * 0.035f;
                float encY = encWave * 2.5f;

                targetRect.localScale = baseScale * encScale;
                targetRect.anchoredPosition = baseAnchoredPosition + Vector2.up * encY;
                targetRect.localRotation = baseRotation;
                break;

            case CharacterReaction.None:
            default:
                ResetTransform();
                break;
        }
    }

    private static float GetDefaultReactionDuration(CharacterReaction reaction)
    {
        switch (reaction)
        {
            case CharacterReaction.Appear: return 0.45f;
            case CharacterReaction.Celebrate: return 0.85f;
            case CharacterReaction.Wave: return 0.7f;
            case CharacterReaction.Nod: return 0.6f;
            case CharacterReaction.FailShake: return 0.65f;
            case CharacterReaction.Encourage: return 0.75f;
            default: return 0.5f;
        }
    }

    private void OnDisable()
    {
        StopAllMotion();
    }

    private void OnDestroy()
    {
        StopAllMotion();
    }
}
