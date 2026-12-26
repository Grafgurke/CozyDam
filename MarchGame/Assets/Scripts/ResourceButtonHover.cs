using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class ResourceButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private int woodCost;
    [SerializeField] private int foodCost;
    [SerializeField] private GameObject woodNeeded;
    [SerializeField] private GameObject foodNeeded;
    [SerializeField] private TextMeshProUGUI woodNeededText;
    [SerializeField] private TextMeshProUGUI foodNeededText;

    private Vector3 originalScale;
    private Vector3 scaledUpSize;
    private bool alwaysShowCost; // There is no hovering with a finger
    private float tweenTime = 0.2f; // Animation duration

    void Start()
    {
        alwaysShowCost = GameInput.UsingTouch;
        originalScale = transform.localScale;
        scaledUpSize = originalScale * 1.2f;

        if (woodNeeded != null)
        {
            woodNeededText.text = "x " + woodCost;
            woodNeeded.SetActive(alwaysShowCost);
        }
        if (foodNeeded != null)
        {
            foodNeededText.text = "x " + foodCost;
            foodNeeded.SetActive(alwaysShowCost);
        }
        if (alwaysShowCost)
        {
            EnlargeCost(woodNeeded);
            EnlargeCost(foodNeeded);
        }
    }

    // Readable on a small screen
    private static void EnlargeCost(GameObject cost)
    {
        if (cost != null)
        {
            cost.transform.localScale *= 1.3f;
            Vector3 position = cost.transform.localPosition;
            cost.transform.localPosition = new Vector3(position.x * 1.3f, position.y, position.z);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        LeanTween.scale(gameObject, scaledUpSize, tweenTime).setEase(LeanTweenType.easeOutQuad).setIgnoreTimeScale(true);

        if (foodNeeded != null)
        {
            foodNeeded.SetActive(true);
        }
        if (woodNeeded != null)
        {
            woodNeeded.SetActive(true);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        LeanTween.scale(gameObject, originalScale, tweenTime).setEase(LeanTweenType.easeOutQuad).setIgnoreTimeScale(true);

        if (foodNeeded != null)
        {
            foodNeeded.SetActive(alwaysShowCost);
        }
        if (woodNeeded != null)
        {
            woodNeeded.SetActive(alwaysShowCost);
        }
    }
}
