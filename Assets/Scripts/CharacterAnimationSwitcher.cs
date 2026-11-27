using System.Collections.Generic;
using UnityEngine;

public class CharacterAnimationSwitcher : MonoBehaviour
{
    [Tooltip("Дочерний объект с компонентом Animator (например, Mickey_Walking)")]
    [SerializeField] private Animator targetAnimator;

    private readonly List<string> stateNames = new List<string>();
    private int currentIndex = 0;

    private void Awake()
    {
        if (targetAnimator == null)
            targetAnimator = GetComponentInChildren<Animator>();

        if (targetAnimator != null && targetAnimator.runtimeAnimatorController != null)
        {
            foreach (AnimationClip clip in targetAnimator.runtimeAnimatorController.animationClips)
            {
                if (clip != null && !stateNames.Contains(clip.name))
                {
                    stateNames.Add(clip.name);
                }
            }
        }
    }

    private void OnEnable()
    {
        currentIndex = 0;
    }

    public void SwitchToNextAnimation()
    {
        if (targetAnimator == null || stateNames.Count == 0) return;

        currentIndex = (currentIndex + 1) % stateNames.Count;
        string nextState = stateNames[currentIndex];

        targetAnimator.CrossFadeInFixedTime(nextState, 0.2f, 0);
    }
}