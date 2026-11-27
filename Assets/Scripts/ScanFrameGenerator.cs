using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class ScanFrameGenerator : MonoBehaviour
{
    public int borderThickness = 8;
    public int cornerLength = 70; // 0 Ч сплошна€ рамка, > 0 Ч стильные уголки видоискател€

    private void Awake()
    {
        int size = 512;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;

        Color clear = new Color(1f, 1f, 1f, 0f);
        Color white = Color.white;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool onBorder = x < borderThickness || x >= size - borderThickness ||
                                y < borderThickness || y >= size - borderThickness;

                bool inCorner = cornerLength <= 0 ||
                                (x < cornerLength && y < cornerLength) ||
                                (x >= size - cornerLength && y < cornerLength) ||
                                (x < cornerLength && y >= size - cornerLength) ||
                                (x >= size - cornerLength && y >= size - cornerLength);

                tex.SetPixel(x, y, (onBorder && inCorner) ? white : clear);
            }
        }

        tex.Apply();
        RawImage rawImg = GetComponent<RawImage>();
        rawImg.texture = tex;
        rawImg.raycastTarget = false;
    }
}