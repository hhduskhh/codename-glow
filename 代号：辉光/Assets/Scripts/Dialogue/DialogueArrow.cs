using UnityEngine;
using UnityEngine.UI;

// 直接画三角形，避免中文字体没有箭头字符时出现方框。
public class DialogueArrow : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = rectTransform.rect;
        Color32 red = new Color32(145, 32, 18, 255);
        mesh.AddVert(new Vector3(r.xMin, r.yMin), red, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMin, r.yMax), red, Vector2.zero);
        mesh.AddVert(new Vector3(r.xMax, r.center.y), red, Vector2.zero);
        mesh.AddTriangle(0, 1, 2);
    }
}
