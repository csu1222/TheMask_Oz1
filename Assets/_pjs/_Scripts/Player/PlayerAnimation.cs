using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    private Animator animator;

    private readonly int hashHorizontal = Animator.StringToHash("Horizontal");
    private readonly int hashVertical = Animator.StringToHash("Vertical");
    private readonly int hashIsGrounded = Animator.StringToHash("IsGrounded");
    private readonly int hashJump = Animator.StringToHash("Jump");
    private readonly int hashIsArmed = Animator.StringToHash("IsArmed"); // ★ 무장 상태 파라미터 추가

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    public void UpdateMoveAnimation(float horizontal, float vertical, bool isRunning, float smoothTime)
    {
        if (animator == null) return;

        float speedMultiplier = (isRunning && vertical > 0.1f) ? 2f : 1f;
        float targetInputX = horizontal * speedMultiplier;
        float targetInputY = vertical * speedMultiplier;

        float currentX = animator.GetFloat(hashHorizontal);
        float currentY = animator.GetFloat(hashVertical);

        animator.SetFloat(hashHorizontal, Mathf.Lerp(currentX, targetInputX, Time.deltaTime / smoothTime));
        animator.SetFloat(hashVertical, Mathf.Lerp(currentY, targetInputY, Time.deltaTime / smoothTime));
    }

    // ★ 무장 상태(True/False)를 애니메이터에 전달하는 함수
    public void SetArmedState(bool isArmed)
    {
        animator?.SetBool(hashIsArmed, isArmed);
    }

    public void SetGrounded(bool isGrounded)
    {
        animator?.SetBool(hashIsGrounded, isGrounded);
    }

    public void PlayJump()
    {
        animator?.SetTrigger(hashJump);
    }
}