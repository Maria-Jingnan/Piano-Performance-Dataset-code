using UnityEngine;
using System.IO;

public class SaveCameraImage : MonoBehaviour
{
    public Camera cam;

    public void SavePNG()
    {
        RenderTexture rt = cam.targetTexture;

        Texture2D tex = new Texture2D(
            rt.width,
            rt.height,
            TextureFormat.RGB24,
            false
        );

        RenderTexture.active = rt;

        tex.ReadPixels(
            new Rect(0, 0, rt.width, rt.height),
            0,
            0
        );

        tex.Apply();

        byte[] bytes = tex.EncodeToPNG();

        File.WriteAllBytes(
            "TopDownPiano.png",
            bytes
        );

        Debug.Log("Saved PNG");
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.P))
        {
            SavePNG();
        }
    }
}

