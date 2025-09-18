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
        Vector3 inputTargetPos = Vector3.zero;
        bool newInput = false;
        // 마우스 우클릭 또는 터치 감지 - 새 Input System 사용 예제
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            inputTargetPos = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            inputTargetPos.z = 0f;
            newInput = true;
        }
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            Vector2 touchPos = Touchscreen.current.primaryTouch.position.ReadValue();
            inputTargetPos = Camera.main.ScreenToWorldPoint(new Vector3(touchPos.x, touchPos.y, 0));
            inputTargetPos.z = 0f;
            newInput = true;
        }

        if (newInput)
        {
            targetPosition = inputTargetPos;
            isMoving = true;

            Vector2 dirVec = targetPosition - transform.position;
            
            if (dirVec.magnitude > 0.01f)
            {
                dirVec.Normalize();
                if (Mathf.Abs(dirVec.x) > Mathf.Abs(dirVec.y))
                    currentDirection = dirVec.x > 0 ? 1 : 2;
                else
                    currentDirection = dirVec.y > 0 ? 3 : 0;
            }
            animator.SetInteger("Direction", currentDirection);  // 즉시 방향 업데이트
        }
        if (isMoving)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
            if (Vector3.Distance(transform.position, targetPosition) < 0.1f)
                isMoving = false;
        }

        animator.SetBool("IsMoving", isMoving);

        // 이동량 계산
        float moveDistance = Vector3.Distance(transform.position, lastPosition);
        lastPosition = transform.position;

        // encounter gauge 증가 (spd가 높으면 덜 차도록)
        if (moveDistance > 0)
        {
            float speedFactor = 1f / moveSpeed; // 속도 역수 (속도 클수록 증가량 감소)
            float increaseAmount = moveDistance * gaugeIncreaseRate * speedFactor;

            encounterGauge += increaseAmount;
            encounterGauge = Mathf.Clamp(encounterGauge, 0f, maxGauge);
            Debug.Log("Encounter Gauge: " + encounterGauge);
            
            // 슬라이더 업데이트
            if (encounterSlider != null)
                encounterSlider.value = encounterGauge;

            // EncounterManager에 확률 체크 요청
            if (encounterManager != null && encounterManager.TryCheckEncounter(encounterGauge))
            {
                encounterGauge = 0f; // 직접 초기화
            }

        }

        // 이동 방향 계산
        Vector2 moveDir = targetPosition - transform.position;

        /*
        int direction = 0; // 0: down, 1: left, 2: right, 3: up
        if (moveDir.magnitude > 0.01f)
        {
            moveDir.Normalize();
            if (Mathf.Abs(moveDir.x) > Mathf.Abs(moveDir.y))
                direction = moveDir.x > 0 ? 1 : 2;
            else
                direction = moveDir.y > 0 ? 3 : 0;
        }

        animator.SetInteger("Direction", direction);
        animator.SetBool("IsMoving", isMoving);
        */
    }
}
