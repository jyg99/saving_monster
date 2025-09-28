using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerController : MonoBehaviour
{
    private Animator animator;
    private Vector3 targetPosition;
    private bool isMoving = false;
    public float moveSpeed = 5f;

    private Vector3 lastPosition;
    public float encounterGauge = 0f;
    public float maxGauge = 10f;
    public float gaugeIncreaseRate = 1f; // 기본 증가량 조절용 상수

    private int currentDirection = 0;

    public Slider encounterSlider;  // UI 슬라이더 연결 필드
    public EncounterManager encounterManager;  // EncounterManager 참조
    public bool canMove = true; 
    void Start()
    {
        animator = GetComponent<Animator>();
        targetPosition = transform.position;
        lastPosition = transform.position;

        // 슬라이더 최대값 및 초기값 설정
        if (encounterSlider != null)
        {
            encounterSlider.maxValue = maxGauge;
            encounterSlider.value = encounterGauge;
        }
    }

    void Update()
{
    if (!canMove) 
    {
        isMoving = false;
        animator.SetBool("IsMoving", false);
        return;
    }
    // 1. 입력 감지 및 목표 위치 설정
    bool newInput = false;
    if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
    {
        targetPosition = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        targetPosition.z = 0f;
        newInput = true;
    }
    else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
    {
        Vector2 touchPos = Touchscreen.current.primaryTouch.position.ReadValue();
        targetPosition = Camera.main.ScreenToWorldPoint(new Vector3(touchPos.x, touchPos.y, 0));
        targetPosition.z = 0f;
        newInput = true;
    }

    if (newInput)
    {
        isMoving = true;
    }
    
    // 2. 이동 처리 및 애니메이션 상태 업데이트
    if (isMoving)
    {
        // 목표 위치로 이동
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);

        // 목표 지점까지 남은 이동 방향 계산
        Vector2 moveDir = targetPosition - transform.position;
        
        // 이동 방향에 따라 Direction 파라미터 설정 (매 프레임 갱신)
        if (moveDir.magnitude > 0.01f)
        {
            if (Mathf.Abs(moveDir.x) > Mathf.Abs(moveDir.y))
            {
                currentDirection = moveDir.x > 0 ? 1 : 2; // Right : Left
            }
            else
            {
                currentDirection = moveDir.y > 0 ? 3 : 0; // Up : Down
            }
            animator.SetInteger("Direction", currentDirection);
        }

        // 목표에 도달하면 멈춤
        if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
        {
            isMoving = false;
        }

    }

    animator.SetBool("IsMoving", isMoving);

    // 3. 인카운터 게이지 계산 (기존 로직 유지)
    float moveDistance = Vector3.Distance(transform.position, lastPosition);
    lastPosition = transform.position;

    if (moveDistance > 0)
    {
        float speedFactor = 1f / moveSpeed;
        float increaseAmount = moveDistance * gaugeIncreaseRate * speedFactor;

        encounterGauge += increaseAmount;
        encounterGauge = Mathf.Clamp(encounterGauge, 0f, maxGauge);
        Debug.Log("Encounter Gauge: " + encounterGauge);
        
        if (encounterSlider != null)
            encounterSlider.value = encounterGauge;

        if (encounterManager != null && encounterManager.TryCheckEncounter(encounterGauge))
        {
            encounterGauge = 0f;
        }
    }
}
    public void StopMovement()
    {
        canMove = false;
        isMoving = false;                // 이동 상태 종료
        targetPosition = transform.position;  // 목표 위치를 현재 위치로 초기화
        animator.SetBool("IsMoving", false);
    }

    public void ResumeMovement()
    {
        canMove = true;
    }
}
