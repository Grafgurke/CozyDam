using System.Collections.Generic;
using UnityEngine;

// Touch only: while beavers are selected, an icon to tap floats over every free tree, field and building site.
// The chosen icon turns green and stays until the beaver gets there.
public class WorkMarkers : MonoBehaviour
{
    private const float iconShare = 0.62f; // Of the bubble
    private static readonly Color chosenColor = new Color(0.55f, 1f, 0.45f);
    private static readonly WorkAssignScript.WorkType[] workTypes =
    {
        WorkAssignScript.WorkType.Wood, WorkAssignScript.WorkType.Farm, WorkAssignScript.WorkType.Build
    };

    private class Marker
    {
        public Transform root;
        public SpriteRenderer bubble;
        public SpriteRenderer icon;
        public Vector3 position;
        public bool chosen;
        public float changedAt;
    }

    // True while the player can pick work, the plain harvest forks step aside then
    public static bool Choosing { get; private set; }

    private MarchGameVariables variables;
    private readonly Dictionary<GameObject, Marker> markers = new Dictionary<GameObject, Marker>();
    private readonly Stack<Marker> pool = new Stack<Marker>();
    private readonly Dictionary<GameObject, bool> wanted = new Dictionary<GameObject, bool>(); // Slot, chosen
    private readonly List<GameObject> outdated = new List<GameObject>();

    public void Initialize(MarchGameVariables marchGameVariables)
    {
        variables = marchGameVariables;
    }

    void OnDisable()
    {
        Choosing = false;
    }

    public void Refresh(bool choosing)
    {
        Choosing = choosing;
        wanted.Clear();
        if(choosing)
        {
            foreach(WorkAssignScript.WorkType type in workTypes)
            {
                foreach(GameObject slot in WorkAssignScript.FreeSlots(type))
                {
                    wanted[slot] = false;
                }
            }
        }
        if(GameInput.UsingTouch)
        {
            foreach(UnitStatus unit in UnitStatus.All)
            {
                if(unit.workSlot != null && unit.currentState == UnitStatus.CurrentState.Idle)
                {
                    wanted[unit.workSlot] = true; // On its way
                }
            }
        }

        outdated.Clear();
        foreach(GameObject slot in markers.Keys)
        {
            if(slot == null || !wanted.ContainsKey(slot))
            {
                outdated.Add(slot);
            }
        }
        foreach(GameObject slot in outdated)
        {
            markers[slot].root.gameObject.SetActive(false);
            pool.Push(markers[slot]);
            markers.Remove(slot);
        }

        float size = Size;
        foreach(KeyValuePair<GameObject, bool> entry in wanted)
        {
            if(!markers.TryGetValue(entry.Key, out Marker marker))
            {
                marker = Show(entry.Key);
            }
            if(marker.chosen != entry.Value)
            {
                marker.chosen = entry.Value;
                marker.changedAt = Time.unscaledTime;
            }
            marker.bubble.color = marker.chosen ? chosenColor : Color.white;
            // A short pop when it appears and when it is chosen
            float age = Time.unscaledTime - marker.changedAt;
            float pop = 1f + (marker.chosen ? 0.6f : 0.2f) * Mathf.Clamp01(1f - age / 0.3f);
            marker.root.localScale = Vector3.one * (size * pop);
            float bob = marker.chosen ? 0.15f * Mathf.Abs(Mathf.Sin(age * 5f)) : 0f;
            marker.root.position = marker.position + Vector3.up * bob;
        }
    }

    // The icon under the finger, if there is one
    public GameObject FindSlot(Vector2 worldPosition)
    {
        GameObject closest = null;
        float closestDistance = Size * 0.6f; // A little bigger than it looks
        foreach(KeyValuePair<GameObject, Marker> entry in markers)
        {
            float distance = Vector2.Distance(entry.Value.position, worldPosition);
            if(entry.Key != null && !entry.Value.chosen && distance < closestDistance)
            {
                closest = entry.Key;
                closestDistance = distance;
            }
        }
        return closest;
    }

    // Big enough for a finger, but not covering the whole map when zoomed out
    public static float Size => Mathf.Clamp(0.2f * Camera.main.orthographicSize, 0.9f, 2f);

    private Marker Show(GameObject slot)
    {
        Marker marker = pool.Count > 0 ? pool.Pop() : Create();
        Durability work = slot.GetComponent<Durability>();
        Sprite sprite = work.isBuilding || work.isDam ? variables.hammerIcon
            : work.resourceType == Durability.ResourceType.Food ? variables.forkIcon
            : variables.axeIcon;
        marker.icon.sprite = sprite;
        marker.icon.transform.localScale = Vector3.one * (iconShare / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
        marker.position = work.MarkerPosition;
        marker.chosen = false;
        marker.changedAt = Time.unscaledTime;
        marker.root.gameObject.SetActive(true);
        markers[slot] = marker;
        return marker;
    }

    private Marker Create()
    {
        Marker marker = new Marker { root = new GameObject("WorkMarker").transform };
        marker.root.SetParent(transform, false);
        marker.bubble = CreateSprite("Bubble", marker.root, 60);
        marker.bubble.sprite = variables.markerBubble;
        marker.bubble.transform.localScale = Vector3.one / variables.markerBubble.bounds.size.y;
        marker.icon = CreateSprite("Icon", marker.root, 61);
        return marker;
    }

    private static SpriteRenderer CreateSprite(string objectName, Transform parent, int order)
    {
        SpriteRenderer renderer = new GameObject(objectName).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(parent, false);
        renderer.sortingLayerID = SortingLayer.NameToID("Beaver");
        renderer.sortingOrder = order;
        return renderer;
    }
}
