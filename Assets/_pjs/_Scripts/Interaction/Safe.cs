using System.Collections;
using UnityEngine;

public class Safe : MonoBehaviour, IInteractable
{
    [System.Serializable]
    public enum SafeState { Locked, Unlocking, Open }

    [Header("상태 설정")]
    [SerializeField] private SafeState currentState = SafeState.Locked;

    [Header("드릴 연출 설정")]
    [SerializeField] private GameObject drillPrefab;      
    [SerializeField] private Transform drillSpawnPoint;   
    [SerializeField] private float unlockTime = 3f;       

    [Header("문 회전(Hinge) 설정")]
    [SerializeField] private Transform doorHinge;         
    [SerializeField] private float openSpeed = 2f;        

    private GameObject activeDrill; 
    private Coroutine unlockCoroutine; 
    private PlayerController interactingPlayer; 
    private int startFrameCount;
    private Outline outline;
    private BoxCollider boxCollider;

    void Awake()
    {
        outline = GetComponent<Outline>();
        boxCollider = GetComponent<BoxCollider>();
    }
    public void Interact()
    {
        if (currentState != SafeState.Locked) return;
        startFrameCount = Time.frameCount;

        interactingPlayer = FindFirstObjectByType<PlayerController>();
        if (interactingPlayer != null)
        {
            interactingPlayer.SetMovementActive(false); 
        }

        unlockCoroutine = StartCoroutine(UnlockRoutine());
    }

    private void Update()
    {
        if (currentState == SafeState.Unlocking && Time.frameCount > startFrameCount)
        {
            if (Input.GetKeyDown(KeyCode.F))
            {
                CancelUnlocking();
            }
        }
    }

    private IEnumerator UnlockRoutine()
    {
        currentState = SafeState.Unlocking;

        Debug.Log("금고 해킹 시작... [F]를 누르면 취소됩니다.");

        if (drillPrefab != null && drillSpawnPoint != null)
        {
            activeDrill = Instantiate(drillPrefab, drillSpawnPoint.position, drillSpawnPoint.rotation);
            activeDrill.transform.SetParent(this.transform); 
        }

        float elapsedTime = 0f;
        while (elapsedTime < unlockTime)
        {
            elapsedTime += Time.deltaTime;
            yield return null; 
        }

        if (activeDrill != null) Destroy(activeDrill);

        Debug.Log("잠금이 해제되었습니다!");
        currentState = SafeState.Open;

        if(boxCollider != null)
        {
            boxCollider.enabled = false;
        }
        if (outline != null)
        {
            outline.OutlineColor = Color.clear;
        }
        if (interactingPlayer != null)
        {
            interactingPlayer.SetMovementActive(true);
        }

        StartCoroutine(OpenDoorRoutine());
    }

    private void CancelUnlocking()
    {
        Debug.Log("금고 해킹이 취소되었습니다.");

        if (unlockCoroutine != null)
        {
            StopCoroutine(unlockCoroutine);
        }

        if (activeDrill != null)
        {
            Destroy(activeDrill);
        }

        if (interactingPlayer != null)
        {
            interactingPlayer.SetMovementActive(true);
            interactingPlayer = null;
        }

        currentState = SafeState.Locked;
    }

    private IEnumerator OpenDoorRoutine()
    {
        Quaternion targetRotation = Quaternion.Euler(0f, -50f, 0f);
        while (Quaternion.Angle(doorHinge.localRotation, targetRotation) > 0.1f)
        {
            doorHinge.localRotation = Quaternion.Slerp(doorHinge.localRotation, targetRotation, Time.deltaTime * openSpeed);
            yield return null;
        }
        doorHinge.localRotation = targetRotation;
    }
    public void SetFocus(bool isFocused)
    {
        if (isFocused)
        {
            if(currentState == SafeState.Open) return;
            outline.OutlineColor = Color.white;
        } else
        {
            outline.OutlineColor = Color.clear;
        }
    }

    public string GetInteractText()
    {
        return currentState switch
        {
            SafeState.Locked => "F 키를 눌러 금고 해킹",
            SafeState.Unlocking => "금고 해킹 중... (취소: F)",
            SafeState.Open => "이미 열린 금고입니다.",
            _ => ""
        };
    }
}