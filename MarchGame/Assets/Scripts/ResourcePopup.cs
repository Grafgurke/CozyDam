using System.Collections.Generic;
using TMPro;
using UnityEngine;

// "+1" with a wood or wheat icon that floats up where a resource was gained
public class ResourcePopup : MonoBehaviour
{
    private const float lifetime = 1f;
    private const float riseSpeed = 1f;
    private const float iconHeight = 0.5f;
    private static readonly List<ResourcePopup> pool = new List<ResourcePopup>();

    private TextMeshPro text;
    private SpriteRenderer icon;
    private float age;

    public static void Show(MarchGameVariables variables, Sprite sprite, int amount, Vector3 position)
    {
        pool.RemoveAll(entry => entry == null); // Popups of a previous scene are gone
        ResourcePopup popup = pool.Find(entry => !entry.gameObject.activeSelf);
        if(popup == null)
        {
            popup = Create(variables.popupFont);
            pool.Add(popup);
        }
        popup.text.text = "+" + amount;
        popup.icon.sprite = sprite;
        popup.icon.transform.localScale = Vector3.one * (iconHeight / sprite.bounds.size.y);
        position.z = 0;
        popup.transform.position = position + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f);
        popup.age = 0f;
        popup.SetAlpha(1f);
        popup.gameObject.SetActive(true);
    }

    // World text drawn on top of everything else in the scene
    public static TextMeshPro CreateText(string objectName, Transform parent, TMP_FontAsset font, float size)
    {
        GameObject textObject = new GameObject(objectName);
        textObject.transform.SetParent(parent, false);
        TextMeshPro text = textObject.AddComponent<TextMeshPro>();
        text.font = font;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = new Vector2(1f, 1f);
        text.sortingLayerID = SortingLayer.NameToID("Beaver");
        text.sortingOrder = 100;
        return text;
    }

    private static ResourcePopup Create(TMP_FontAsset font)
    {
        ResourcePopup popup = new GameObject("ResourcePopup").AddComponent<ResourcePopup>();
        popup.text = CreateText("Amount", popup.transform, font, 6f);
        popup.text.transform.localPosition = new Vector3(-0.45f, 0f, 0f);
        popup.text.alignment = TextAlignmentOptions.Right; // Longer numbers grow away from the icon
        popup.icon = new GameObject("Icon").AddComponent<SpriteRenderer>();
        popup.icon.transform.SetParent(popup.transform, false);
        popup.icon.transform.localPosition = new Vector3(0.35f, 0f, 0f);
        popup.icon.sortingLayerID = popup.text.sortingLayerID;
        popup.icon.sortingOrder = popup.text.sortingOrder;
        return popup;
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;
        SetAlpha(Mathf.Clamp01(2f * (1f - age / lifetime)));
        if(age >= lifetime)
        {
            gameObject.SetActive(false);
        }
    }

    private void SetAlpha(float alpha)
    {
        text.alpha = alpha;
        icon.color = new Color(1f, 1f, 1f, alpha);
    }
}
