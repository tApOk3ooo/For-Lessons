using UnityEngine;
using UnityEngine.InputSystem;

public class AnimatorController : MonoBehaviour
{
    [SerializeField] private Animator _animator;

    private static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
    private static readonly int ActionTriggerHash = Animator.StringToHash("Action");

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        bool isWalking = keyboard.dKey.isPressed || keyboard.aKey.isPressed;

        _animator.SetBool(IsWalkingHash, isWalking);

        if (keyboard.spaceKey.wasPressedThisFrame)
        {
            _animator.SetTrigger(ActionTriggerHash);
        }
    }

    public void AnimationEventTriggered()
    {
        print($"Animation Event вызыван на объекте {gameObject.name}");
    }
}
