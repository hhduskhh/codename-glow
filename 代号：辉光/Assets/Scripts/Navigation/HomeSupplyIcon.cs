using UnityEngine;
using UnityEngine.UI;

// 账单上用普通 uGUI 线段画三个简单印刷图标，不需要额外图片或字体。
public static class HomeSupplyIcon
{
    public static void Draw(RectTransform parent, FamilySupply supply, Color ink)
    {
        if (supply == FamilySupply.Food)
        {
            Path(parent, ink, true, -25,-8, -19,5, -6,15, 11,17, 25,9, 27,-3, 17,-13, -7,-17, -21,-15);
            Path(parent, ink, false, -15,6, -10,0, -5,-2);
            Path(parent, ink, false, -2,11, 4,5, 7,3);
            Path(parent, ink, false, 12,11, 17,5, 20,1);
        }
        else if (supply == FamilySupply.Water)
        {
            Path(parent, ink, true, -9,25, 9,25, 9,19, -9,19);
            Path(parent, ink, true, -8,19, -8,11, -14,6, -14,-24, 14,-24, 14,6, 8,11, 8,19);
            Path(parent, ink, true, -10,1, 10,1, 10,-14, -10,-14);
        }
        else
        {
            Path(parent, ink, false, -8,14, -8,21, 8,21, 8,14);
            Path(parent, ink, true, -24,14, 24,14, 24,-21, -24,-21);
            Path(parent, ink, false, -19,8, 19,8);
            Path(parent, ink, true, -3,4, 3,4, 3,-1, 8,-1, 8,-7, 3,-7, 3,-12, -3,-12, -3,-7, -8,-7, -8,-1, -3,-1);
        }
    }

    private static void Path(RectTransform parent, Color ink, bool closed, params float[] coordinates)
    {
        int length = coordinates.Length / 2;
        for (int i = 0; i < length - (closed ? 0 : 1); i++)
        {
            int j = (i + 1) % length;
            Vector2 a = new Vector2(coordinates[i * 2], coordinates[i * 2 + 1]);
            Vector2 b = new Vector2(coordinates[j * 2], coordinates[j * 2 + 1]);
            Vector2 delta = b - a;
            GameObject line = new GameObject("InkStroke", typeof(RectTransform));
            line.layer = parent.gameObject.layer;
            RectTransform rect = line.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.anchoredPosition = (a + b) * .5f;
            rect.sizeDelta = new Vector2(delta.magnitude + 1.5f, 3.1f);
            rect.localEulerAngles = new Vector3(0f,0f,Mathf.Atan2(delta.y,delta.x) * Mathf.Rad2Deg);
            Image image = line.AddComponent<Image>();
            image.color = ink;
            image.raycastTarget = false;
        }
    }
}
