using UnityEngine;
using System.Collections.Generic;

public class UnitSelection : MonoBehaviour
{
    private Vector2 startMousePos;
    private Vector2 currentMousePos;
    private Vector2 _startMousePos;
    private Vector2 _currentMousePos;
    private bool isSelecting = false;
    private List<GameObject> selectedUnits = new List<GameObject>();
    public bool isBuildingUnit = false;
    public Texture2D cursorTextureWood;
    public Texture2D cursorTextureBuilding;
    public Texture2D cursorTextureFarm;
    public RectTransform selectionBox;
    public bool inMenu = false;
    [Header("Touch")]
    public GameObject selectButton;
    public TMPro.TextMeshProUGUI selectText;
    private WorkMarkers workMarkers;

    void Start()
    {
        workMarkers = gameObject.AddComponent<WorkMarkers>();
        workMarkers.Initialize(FindFirstObjectByType<UIManager>().marchGameVariables);
        GameInput.DragSelects = false;
    }

    // After all orders of this frame
    void LateUpdate()
    {
        bool playing = GameInput.UsingTouch && !isBuildingUnit && !inMenu;
        if(!playing)
        {
            GameInput.DragSelects = false;
        }
        workMarkers.Refresh(playing && selectedUnits.Count > 0);
        if(selectButton != null) // The main menu has none
        {
            selectButton.SetActive(playing);
            selectText.text = GameInput.DragSelects ? "Cancel" : selectedUnits.Count > 0 ? "Deselect" : "Select";
        }
    }

    // Called by the select button: the next drag draws a box around beavers
    public void ToggleSelectMode()
    {
        GameInput.DragSelects = !GameInput.DragSelects && selectedUnits.Count == 0;
        ClearSelection();
    }

    void Update()
    {
        if(isBuildingUnit || inMenu)
        {
            if(isSelecting)
            {
                isSelecting = false;
                selectionBox.gameObject.SetActive(false);
            }
            return;
        }
        if(GameInput.PressCancelled)
        {
            isSelecting = false;
            selectionBox.gameObject.SetActive(false);
        }

        // Left mouse button selects units, a finger only in select mode
        if (GameInput.PressStarted && !GameInput.PressOnUI)
        {
            if(!GameInput.UsingTouch)
            {
                ClearSelection();
            }
            startMousePos = Camera.main.ScreenToWorldPoint(GameInput.Position);
            _startMousePos = GameInput.Position;
            isSelecting = true;
        }

        if (isSelecting && (GameInput.Pressed || GameInput.PressEnded))
        {
            currentMousePos = Camera.main.ScreenToWorldPoint(GameInput.Position);
            _currentMousePos = GameInput.Position;
            UpdateSelectionBox();
            // A finger that hardly moved is a tap
            selectionBox.gameObject.SetActive(!GameInput.UsingTouch || (GameInput.IsDrag && GameInput.DragSelects));
        }

        if (GameInput.PressEnded && isSelecting)
        {
            isSelecting = false;
            selectionBox.gameObject.SetActive(false);
            if(GameInput.UsingTouch && !GameInput.IsDrag)
            {
                Tap(currentMousePos);
            }
            else if(!GameInput.UsingTouch || GameInput.DragSelects)
            {
                ClearSelection();
                SelectUnits();
                GameInput.DragSelects = GameInput.DragSelects && selectedUnits.Count == 0; // Try again after a miss
            }
        }

        if(GameInput.UsingTouch)
        {
            return; // No mouse cursor and no right button
        }

        //color mouse cursor when hovering over wood resource

        Vector2 mousePosition = Camera.main.ScreenToWorldPoint(GameInput.Position);
        RaycastHit2D hit = FindWork(mousePosition);
        if(selectedUnits.Count > 0)
        {
            switch (hit.collider)
            {
                case null:
                    Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                    break;
                case { } _ when hit.collider.CompareTag("Tree"):
                    if (cursorTextureWood != null)
                    { 
                        Vector2 hotspot = new Vector2(cursorTextureWood.width / 2, cursorTextureWood.height / 2);
                        Cursor.SetCursor(cursorTextureWood, hotspot, CursorMode.Auto);
                    }
                    break;
                case { } _ when hit.collider.CompareTag("FoodResource"):
                    if (cursorTextureFarm != null)
                    {
                        Vector2 hotspot = new Vector2(cursorTextureFarm.width / 2, cursorTextureFarm.height / 2);
                        Cursor.SetCursor(cursorTextureFarm, hotspot, CursorMode.Auto);
                    }
                    break;
                case { } _ when hit.collider.CompareTag("Building"):
                    if (cursorTextureBuilding != null)
                    {
                        Vector2 hotspot = new Vector2(cursorTextureBuilding.width / 2, cursorTextureBuilding.height / 2);
                        Cursor.SetCursor(cursorTextureBuilding, hotspot, CursorMode.Auto);
                    }
                    break;
                case { } _ when hit.collider.CompareTag("DamBuilding"):
                    if (cursorTextureBuilding != null)
                    {
                        Vector2 hotspot = new Vector2(cursorTextureBuilding.width / 2, cursorTextureBuilding.height / 2);
                        Cursor.SetCursor(cursorTextureBuilding, hotspot, CursorMode.Auto);
                    }
                    break;
                default:
                    Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                    break;
            }
        }
        else
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        // Right mouse button gives orders
        if (GameInput.RightPressed && !GameInput.IsOverUI(GameInput.Position) && selectedUnits.Count > 0)
        {
            GiveOrder(mousePosition, hit);
        }
    }

    // Trees, farms and unfinished buildings
    RaycastHit2D FindWork(Vector2 worldPosition)
    {
        return Physics2D.Raycast(worldPosition, Vector2.zero, Mathf.Infinity, LayerMask.GetMask("UI"));
    }

    void GiveOrder(Vector2 worldPosition, RaycastHit2D hit)
    {
        if (hit.collider != null && hit.collider.CompareTag("Tree"))
        {
            GameObject clickedTree = hit.collider.gameObject;
            SendSelectedToWork(clickedTree.GetComponent<Durability>().workAssignScript, clickedTree);
        }
        else if(hit.collider != null && (hit.collider.CompareTag("Building") || hit.collider.CompareTag("FoodResource") || hit.collider.CompareTag("DamBuilding")))
        {
            WorkAssignScript workAssign = hit.collider.GetComponent<WorkAssignScript>();
            SendSelectedToWork(workAssign, workAssign.WalkToPoints[0]);
        }
        else
        {
            MoveUnitsTo(worldPosition);
        }
    }

    // Tap an icon to start that work, a beaver to add or remove it, or anything else to give an order
    void Tap(Vector2 worldPosition)
    {
        GameObject slot = workMarkers.FindSlot(worldPosition);
        if(slot != null && selectedUnits.Count > 0)
        {
            SendSelectedToWork(slot.GetComponent<Durability>().workAssignScript, slot);
            return;
        }
        RaycastHit2D hit = FindWork(worldPosition);
        GameObject unit = null;
        if(selectedUnits.Count == 0)
        {
            // Nothing to order around yet, so a near miss is fine
            float unitsPerPixel = 2f * Camera.main.orthographicSize / Screen.height;
            unit = FindUnit(worldPosition, Mathf.Max(0.5f, Screen.dpi * 0.15f * unitsPerPixel));
        }
        else if(hit.collider == null || hit.collider.CompareTag("WoodCutter"))
        {
            unit = FindUnit(worldPosition, 0.05f);
        }

        if(unit != null)
        {
            bool select = !selectedUnits.Remove(unit);
            unit.GetComponent<UnitStatus>().SetSelected(select);
            if(select)
            {
                selectedUnits.Add(unit);
            }
        }
        else if(selectedUnits.Count > 0)
        {
            GiveOrder(worldPosition, hit);
        }
    }

    GameObject FindUnit(Vector2 worldPosition, float radius)
    {
        GameObject closest = null;
        float closestDistance = float.MaxValue;
        foreach (Collider2D collider in Physics2D.OverlapCircleAll(worldPosition, radius))
        {
            float distance = Vector2.Distance(collider.bounds.center, worldPosition);
            if (collider.CompareTag("WoodCutter") && distance < closestDistance)
            {
                closest = collider.gameObject;
                closestDistance = distance;
            }
        }
        return closest;
    }

    void ClearSelection()
    {
        foreach (GameObject unit in selectedUnits)
        {
            unit.GetComponent<UnitStatus>().SetSelected(false);
        }
        selectedUnits.Clear();
    }

    // Every unit gets its own spot around the target, so the group doesn't fight over one point
    void MoveUnitsTo(Vector3 target)
    {
        List<GameObject> units = new List<GameObject>(selectedUnits);
        for (int i = 0; units.Count > 0; i++)
        {
            float angle = i * 2.4f; // Golden angle, fills a circle evenly
            float radius = 1.1f * Mathf.Sqrt(i);
            Vector3 spot = target + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.7f, 0f);

            GameObject closest = units[0];
            foreach (GameObject unit in units)
            {
                if(SimpleGoalNavigationScript.FlatDistance(unit.transform.position, spot) < SimpleGoalNavigationScript.FlatDistance(closest.transform.position, spot))
                {
                    closest = unit;
                }
            }
            units.Remove(closest);

            UnitStatus status = closest.GetComponent<UnitStatus>();
            if(status.currentWorkAssign != null)
            {
                status.currentWorkAssign.UnAssignWork(status);
            }
            status.ClearWork();
            closest.GetComponent<SimpleGoalNavigationScript>().MoveTo(spot);
        }
    }

    // One unit takes the clicked spot, the others spread out over free work of the same kind
    void SendSelectedToWork(WorkAssignScript workAssign, GameObject clickedSlot)
    {
        foreach(GameObject unit in selectedUnits)
        {
            UnitStatus unitStatus = unit.GetComponent<UnitStatus>();
            unitStatus.SetSelected(false);
            if(unitStatus.workSlot == clickedSlot)
            {
                continue; // Already on it
            }
            unitStatus.SetWorkAssign(workAssign);
            WorkAssignScript.SendToWork(unitStatus, workAssign.workType, clickedSlot);
        }
        selectedUnits.Clear();
    }

    void SelectUnits()
    {
        Vector2 center = (startMousePos + currentMousePos) / 2f;
        Vector2 size = new Vector2(Mathf.Abs(currentMousePos.x - startMousePos.x), Mathf.Abs(currentMousePos.y - startMousePos.y));

        Collider2D[] colliders = Physics2D.OverlapBoxAll(center, size, 0f);

        selectedUnits.Clear();
        foreach (Collider2D collider in colliders)
        {
            if (collider.CompareTag("WoodCutter"))
            {
                selectedUnits.Add(collider.gameObject);
                Debug.Log("Selected: " + collider.name);
                collider.gameObject.GetComponent<UnitStatus>().SetSelected(true);
            }
        }
    }

    void UpdateSelectionBox()
    {
        Vector2 boxStart = _startMousePos;
        Vector2 boxEnd = _currentMousePos;
        
        Vector2 min = Vector2.Min(boxStart, boxEnd);
        Vector2 max = Vector2.Max(boxStart, boxEnd);
        Vector2 size = max - min;
        
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            selectionBox.parent as RectTransform,
            min + size/2f,
            null, 
            out Vector2 localPos
        );
        
        selectionBox.localPosition = localPos;
        selectionBox.sizeDelta = size / selectionBox.parent.lossyScale.x; // The canvas is scaled to the screen
    }
}