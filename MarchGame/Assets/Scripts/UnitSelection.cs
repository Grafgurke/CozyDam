using UnityEngine;
using System.Collections.Generic;
using UnityEngine.EventSystems;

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
        bool pointerOverUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        // Left mouse button selects units
        if (Input.GetMouseButtonDown(0) && !pointerOverUI)
        {
            foreach (GameObject unit in selectedUnits)
            {
                unit.GetComponent<UnitStatus>().SetSelected(false);
            }
            selectedUnits.Clear();
            startMousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            _startMousePos = Input.mousePosition;
            isSelecting = true;
            selectionBox.gameObject.SetActive(true);
        }

        if (Input.GetMouseButton(0) && isSelecting)
        {
            currentMousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            _currentMousePos = Input.mousePosition;
            UpdateSelectionBox();
        }

        if (Input.GetMouseButtonUp(0) && isSelecting)
        {
            isSelecting = false;
            selectionBox.gameObject.SetActive(false);
            SelectUnits();
        }

        //color mouse cursor when hovering over wood resource

        RaycastHit2D hit = Physics2D.Raycast(
        Camera.main.ScreenToWorldPoint(Input.mousePosition), 
        Vector2.zero,
        Mathf.Infinity,
        LayerMask.GetMask("UI")
        );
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
        if (Input.GetMouseButtonDown(1) && !pointerOverUI && selectedUnits.Count > 0)
        {
            Vector3 worldClickPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            worldClickPosition.z = 0; // Ensure correct 2D positioning

            //TO DO show different mouse cursor when hovering over wood resource
           // RaycastHit2D hit = Physics2D.Raycast(worldClickPosition, Vector2.zero);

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
                MoveUnitsTo(worldClickPosition);
            }
        }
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
        selectionBox.sizeDelta = size;
    }
}