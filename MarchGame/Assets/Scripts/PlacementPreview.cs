using System.Collections.Generic;
using UnityEngine;

// Colors the building preview and its tiles green or red. With touch it also shows a check mark to tap and a hint.
public class PlacementPreview : MonoBehaviour
{
    private const int sortingOrder = 40; // Above trees and beavers
    private static readonly Color validColor = new Color(0.35f, 1f, 0.3f);
    private static readonly Color invalidColor = new Color(1f, 0.2f, 0.15f);

    private MarchGameVariables variables;
    private TMPro.TextMeshProUGUI hint;
    private SpriteRenderer confirmIcon;
    private readonly List<SpriteRenderer> tiles = new List<SpriteRenderer>();
    private readonly HashSet<GameObject> prepared = new HashSet<GameObject>();

    public void Initialize(MarchGameVariables marchGameVariables, TMPro.TextMeshProUGUI hintText)
    {
        variables = marchGameVariables;
        hint = hintText;
        hint.gameObject.SetActive(false);
        confirmIcon = CreateSprite("ConfirmIcon", variables.confirmIcon, sortingOrder + 30);
        confirmIcon.gameObject.SetActive(false);
    }

    public void Show(GameObject preview, List<Vector3> tileCenters, bool valid, bool confirmable)
    {
        Prepare(preview);
        preview.SetActive(true);
        Color color = valid ? validColor : invalidColor;
        float top = float.MinValue;
        foreach(SpriteRenderer sprite in preview.GetComponentsInChildren<SpriteRenderer>())
        {
            Color tint = Color.Lerp(Color.white, color, 0.6f);
            tint.a = 0.8f;
            sprite.color = tint;
            top = Mathf.Max(top, sprite.bounds.max.y);
        }

        while(tiles.Count < tileCenters.Count)
        {
            SpriteRenderer tile = CreateSprite("PreviewTile", variables.previewTile, sortingOrder - 1);
            tile.transform.localScale = Vector3.one * (2f / variables.previewTile.bounds.size.x); // A tile is 2 wide
            tiles.Add(tile);
        }
        for(int i = 0; i < tiles.Count; i++)
        {
            tiles[i].gameObject.SetActive(i < tileCenters.Count);
            if(i < tileCenters.Count)
            {
                tiles[i].transform.position = tileCenters[i];
                tiles[i].color = color;
            }
        }

        confirmIcon.gameObject.SetActive(valid && confirmable);
        float size = WorkMarkers.Size;
        float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 5f); // The game is paused while building
        confirmIcon.transform.localScale = Vector3.one * (size * pulse / variables.confirmIcon.bounds.size.y);
        if(confirmIcon.gameObject.activeSelf)
        {
            confirmIcon.transform.position = FindIconPosition(tileCenters, top, size);
        }
    }

    // Above the preview, or next to it where a button would cover the icon
    private static Vector3 FindIconPosition(List<Vector3> tileCenters, float top, float size)
    {
        Camera camera = Camera.main;
        Bounds area = new Bounds(tileCenters[0], Vector3.zero);
        foreach(Vector3 center in tileCenters)
        {
            area.Encapsulate(new Bounds(center, new Vector3(2f, 1f, 0f)));
        }
        float highest = camera.transform.position.y + 0.6f * camera.orthographicSize; // Below the top bar
        float gap = 0.6f * size;
        Vector3[] positions =
        {
            new Vector3(tileCenters[0].x, Mathf.Min(top + gap, highest), 0f),
            new Vector3(tileCenters[0].x, area.min.y - gap, 0f),
            new Vector3(area.max.x + gap, area.center.y, 0f),
            new Vector3(area.min.x - gap, area.center.y, 0f)
        };
        foreach(Vector3 position in positions)
        {
            Vector3 screen = camera.WorldToScreenPoint(position);
            if(new Rect(0f, 0f, Screen.width, Screen.height).Contains(screen) && !GameInput.IsOverUI(screen))
            {
                return position;
            }
        }
        return positions[0];
    }

    public void Hide(GameObject preview)
    {
        if(preview != null)
        {
            preview.SetActive(false);
        }
        foreach(SpriteRenderer tile in tiles)
        {
            tile.gameObject.SetActive(false);
        }
        confirmIcon.gameObject.SetActive(false);
    }

    // Null hides the hint
    public void SetHint(string text)
    {
        hint.gameObject.SetActive(text != null);
        if(text != null)
        {
            hint.text = text;
        }
    }

    public bool IsOnConfirmIcon(Vector2 worldPosition)
    {
        return confirmIcon.gameObject.activeSelf && Vector2.Distance(confirmIcon.transform.position, worldPosition) < WorkMarkers.Size * 0.6f;
    }

    // Trees must not cover the preview
    private void Prepare(GameObject preview)
    {
        if(!prepared.Add(preview))
        {
            return;
        }
        int layer = SortingLayer.NameToID("Beaver");
        foreach(SpriteRenderer sprite in preview.GetComponentsInChildren<SpriteRenderer>(true))
        {
            sprite.sortingLayerID = layer;
            sprite.sortingOrder += sortingOrder;
        }
        foreach(UnityEngine.Rendering.SortingGroup group in preview.GetComponentsInChildren<UnityEngine.Rendering.SortingGroup>(true))
        {
            group.sortingLayerID = layer;
            group.sortingOrder += sortingOrder;
        }
    }

    private SpriteRenderer CreateSprite(string objectName, Sprite sprite, int order)
    {
        SpriteRenderer renderer = new GameObject(objectName).AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(transform, false);
        renderer.sprite = sprite;
        renderer.sortingLayerID = SortingLayer.NameToID("Beaver");
        renderer.sortingOrder = order;
        return renderer;
    }
}
