using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class UnitStatus : MonoBehaviour
{
    public enum CurrentState
    {
        Idle,
        WoodCutting,
        Farming,
        Building
    }
    public Animator animator;
    public WorkAssignScript currentWorkAssign;
    public CurrentState currentState;
    public SimpleGoalNavigationScript simpleGoalNavigationScript;
    public GameObject unit;
    public GameObject workSlot;
    // Changes with every new order, so walks started by an older order know to stop
    [System.NonSerialized] public int orderId;
    public List <Renderer> renderers;
    private MaterialPropertyBlock propBlock;
    public SortingGroup sortingGroup;
    public GameObject lamp;
    private static readonly int OutlineToggle = Shader.PropertyToID("_SwitchOutlineBool"); // Replace with your property name
    private DayNightHandler dayNightHandler;
    private TMPro.TextMeshPro alert;

    public static readonly List<UnitStatus> All = new List<UnitStatus>();

    void OnEnable()
    {
        All.Add(this);
    }
    void OnDisable()
    {
        All.Remove(this);
    }
    void Awake()
    {
        dayNightHandler = FindFirstObjectByType<DayNightHandler>();
        propBlock = new MaterialPropertyBlock();
        dayNightHandler.nightEvent.AddListener(ToggleLamp);
        dayNightHandler.dayEvent.AddListener(ToggleLamp);
    }
    void Start()
    {
        if(dayNightHandler.isNight)
        {
            ToggleLamp();
        }
        currentState = CurrentState.Idle;
    }
    void Update()
    {
        if((currentState == CurrentState.WoodCutting || currentState== CurrentState.Farming || currentState== CurrentState.Building)  && workSlot == null)
        {
            // The work was destroyed, for example by the flood, so look for more of the same
            WorkAssignScript.WorkType type = currentState == CurrentState.WoodCutting ? WorkAssignScript.WorkType.Wood
                : currentState == CurrentState.Farming ? WorkAssignScript.WorkType.Farm
                : WorkAssignScript.WorkType.Build;
            WorkAssignScript.SendToWork(this, type);
        }
    }

    public void SetState(CurrentState newState)
    {
        currentState = newState;
        switch (currentState)
        {
            case CurrentState.Idle:
                animator.SetBool("walking", false);
                animator.SetBool("woodCutting", false);
                animator.SetBool("farming", false);
                animator.SetBool("building", false);
                break;
            case CurrentState.WoodCutting:
                simpleGoalNavigationScript.SetFacing(true);
                animator.SetBool("woodCutting", true);
                break;
            case CurrentState.Farming:
                simpleGoalNavigationScript.SetFacing(true);
                animator.SetBool("farming", true);
                break;
            case CurrentState.Building:
                animator.SetBool("building", true);
                break;
        }
    }
    // needsAttention: the unit stopped without being told to, so point it out to the player
    public void ClearWork(bool needsAttention = false)
    {
        orderId++;
        workSlot = null;
        currentWorkAssign = null;
        SetState(CurrentState.Idle);
        ShowAlert(needsAttention);
    }
    public void ShowAlert(bool show)
    {
        if(alert == null)
        {
            if(!show)
            {
                return;
            }
            alert = ResourcePopup.CreateText("Alert", transform, dayNightHandler.marchGameVariables.popupFont, 14f);
            alert.text = "!";
            alert.color = new Color(1f, 0.8f, 0.2f);
            alert.transform.localPosition = new Vector3(0f, 2.4f, 0f);
        }
        alert.gameObject.SetActive(show);
    }
    public void SetWorkAssign(WorkAssignScript newWorkAssign)
    {
        if(currentWorkAssign != null)
        {
            currentWorkAssign.UnAssignWork(this);
        }
        currentWorkAssign = newWorkAssign;
    }
    public void SetSelected(bool isSelected)
    {
        foreach(Renderer renderer in renderers)
        {
            renderer.GetPropertyBlock(propBlock);
            propBlock.SetFloat(OutlineToggle, isSelected ? 1 : 0);
            renderer.SetPropertyBlock(propBlock);
            sortingGroup.sortingOrder = isSelected ? 3 : 2;

        }
    }
    public void ToggleLamp()
    {
        lamp.SetActive(!lamp.activeSelf);
    }
    public void Deselect()
    {
        SetSelected(false);
    }
}
