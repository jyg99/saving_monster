using UnityEngine;
using UnityEngine.EventSystems;
public class HoldButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public int statIndex;
    public StatAllocationPanel statAllocationPanel;

    private bool isHolding = false;
    private float holdDuration = 0f;
    private float holdInterval = 0.2f; 

    public void OnPointerDown(PointerEventData eventData)
    {
        isHolding = true;
        holdDuration = 0f;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isHolding = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHolding = false;
    }

    private void Update()
    {
        if (isHolding)
        {
            holdDuration += Time.deltaTime;
            if (holdDuration >= holdInterval)
            {
                holdDuration = 0f;
                statAllocationPanel.OnStatButtonHold(statIndex);
            }
        }
    }
}