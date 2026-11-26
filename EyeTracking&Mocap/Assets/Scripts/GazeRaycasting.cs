using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

public class GazeRayCasting : MonoBehaviour
{
    public string csvFilePath; // For eye gaze csv
    //public string hitCsvPath; //  For saving uv coordinates
    public string modelHitCsvPath; // For saving hits on the model
    public string planeHitCsvPath; // For saving hits on the planes

    public Vector3 right_origin;
    public Vector3 right_direction;
    public Vector3 left_origin;
    public Vector3 left_direction;
    //public LayerMask layerMask;
    public LayerMask modelLayerMask;
    public LayerMask planeLayerMask;

    public Renderer keysRenderer;
    public Renderer coverRenderer;
    public Renderer sheetRenderer;
    Texture2D keystexture;
    Texture2D covertexture;
    Texture2D sheettexture;

    //public GameObject drawingPlane;
    //public bool drawingPlanes = true;
    public bool drawAverage = false;
    
    private List<GazeInfo> gazeOrientationInfos = new List<GazeInfo>();
    //private List<GazeHitInfo> gazeHitInfos = new List<GazeHitInfo>();
    private List<GazeHitInfo> modelHitInfos = new List<GazeHitInfo>();

    private List<GazeHitInfo> planeHitInfos = new List<GazeHitInfo>();
    
    public float currentTimestamp;
    //int currentTS = 0;


    void Start()
    {
        LoadCSV();

        // Create completely separate materials
        keysRenderer.material = new Material(Shader.Find("Unlit/Texture"));
        coverRenderer.material = new Material(Shader.Find("Unlit/Texture"));
        sheetRenderer.material = new Material(Shader.Find("Unlit/Texture"));

        // Create textures
        keystexture = new Texture2D(2048, 2048, TextureFormat.RGBA32, false);
        covertexture = new Texture2D(2048, 2048, TextureFormat.RGBA32, false);
        sheettexture = new Texture2D(2048, 2048, TextureFormat.RGBA32, false);

        FillTexture(keystexture, Color.gray); // gray
        FillTexture(covertexture, new Color(0.15f, 0.15f, 0.15f)); // dark gray
        FillTexture(sheettexture, new Color(0.30f, 0.20f, 0.12f));//brown

        keystexture.Apply();
        covertexture.Apply();
        sheettexture.Apply();

        // Assign textures
        keysRenderer.material.mainTexture = keystexture;
        coverRenderer.material.mainTexture = covertexture;
        sheetRenderer.material.mainTexture = sheettexture;

        // DEBUG
        Debug.Log("Keys Material ID: " + keysRenderer.material.GetInstanceID());
        Debug.Log("Cover Material ID: " + coverRenderer.material.GetInstanceID());
        Debug.Log("Sheet Material ID: " + sheetRenderer.material.GetInstanceID());

        Debug.Log("Keys Texture ID: " + keystexture.GetInstanceID());
        Debug.Log("Cover Texture ID: " + covertexture.GetInstanceID());
        Debug.Log("Sheet Texture ID: " + sheettexture.GetInstanceID());

        StartCoroutine(UpdateOrientation());
    }

    void FillTexture(Texture2D tex, Color col)
    {

        for (int x = 0; x < tex.width; x++)
        {
            for (int y = 0; y < tex.height; y++)
            {
                tex.SetPixel(x, y, col);
            }
        }
    }



    void FixedUpdate()
    {
        //
        // Transformed rays
       

        Vector3 rightOrigin =
            transform.TransformPoint(right_origin);

        Vector3 rightDirection =
            transform.TransformDirection(right_direction);

        Vector3 leftOrigin =
            transform.TransformPoint(left_origin);

        Vector3 leftDirection =
            transform.TransformDirection(left_direction);

        

        // Model raycasts
        RaycastHit rightModelHit;
        RaycastHit leftModelHit;

        bool rightModelSuccess = Physics.Raycast(
            rightOrigin,
            rightDirection,
            out rightModelHit,
            Mathf.Infinity,
            modelLayerMask
        );

        bool leftModelSuccess = Physics.Raycast(
            leftOrigin,
            leftDirection,
            out leftModelHit,
            Mathf.Infinity,
            modelLayerMask
        );

        
        // Plane RAYCASTS
        RaycastHit rightPlaneHit;
        RaycastHit leftPlaneHit;

        bool rightPlaneSuccess = Physics.Raycast(
            rightOrigin,
            rightDirection,
            out rightPlaneHit,
            Mathf.Infinity,
            planeLayerMask
        );

        bool leftPlaneSuccess = Physics.Raycast(
            leftOrigin,
            leftDirection,
            out leftPlaneHit,
            Mathf.Infinity,
            planeLayerMask
        );

       
        // Debug rays
        Debug.DrawRay(
            rightOrigin,
            rightDirection * 10f,
            rightModelSuccess ? Color.green : Color.red
        );

        Debug.DrawRay(
            leftOrigin,
            leftDirection * 10f,
            leftModelSuccess ? Color.cyan : Color.red
        );

        // Draw average
       

        if (drawAverage)
        {
           
            // Model average
            

            if (
                rightModelSuccess &&
                leftModelSuccess &&
                rightModelHit.collider ==
                leftModelHit.collider
            )
            {
                Vector2 avgUV =
                    (
                        rightModelHit.textureCoord +
                        leftModelHit.textureCoord
                    ) / 2f;

                modelHitInfos.Add(new GazeHitInfo
                {
                    timestamp = currentTimestamp,
                    uvCoord = avgUV,
                    eye = "average",
                    hitObjects = rightModelHit.collider.name
                });
            }

            
            // Plane average
            

            if (
                rightPlaneSuccess &&
                leftPlaneSuccess &&
                rightPlaneHit.collider ==
                leftPlaneHit.collider
            )
            {
                Vector2 avgUV =
                    (
                        rightPlaneHit.textureCoord +
                        leftPlaneHit.textureCoord
                    ) / 2f;

                // DRAW ONLY ON PLANES

                DrawOnCorrectTexture(
                    rightPlaneHit,
                    avgUV,
                    Color.blue
                );

                planeHitInfos.Add(new GazeHitInfo
                {
                    timestamp = currentTimestamp,
                    uvCoord = avgUV,
                    eye = "average",
                    hitObjects = rightPlaneHit.collider.name
                });
            }
        }

      
        // Individual EYES
     

        else
        {
            
            // Right model
            

            if (rightModelSuccess)
            {
                modelHitInfos.Add(new GazeHitInfo
                {
                    timestamp = currentTimestamp,
                    uvCoord = rightModelHit.textureCoord,
                    eye = "right",
                    hitObjects = rightModelHit.collider.name
                });
            }

           
            // Left model
            

            if (leftModelSuccess)
            {
                modelHitInfos.Add(new GazeHitInfo
                {
                    timestamp = currentTimestamp,
                    uvCoord = leftModelHit.textureCoord,
                    eye = "left",
                    hitObjects = leftModelHit.collider.name
                });
            }

           
            // Right plane
            

            if (rightPlaneSuccess)
            {
                DrawOnCorrectTexture(
                    rightPlaneHit,
                    rightPlaneHit.textureCoord,
                    Color.green
                );

                planeHitInfos.Add(new GazeHitInfo
                {
                    timestamp = currentTimestamp,
                    uvCoord = rightPlaneHit.textureCoord,
                    eye = "right",
                    hitObjects = rightPlaneHit.collider.name
                });
            }

            
            // Left plane
            

            if (leftPlaneSuccess)
            {
                DrawOnCorrectTexture(
                    leftPlaneHit,
                    leftPlaneHit.textureCoord,
                    Color.cyan
                );

                planeHitInfos.Add(new GazeHitInfo
                {
                    timestamp = currentTimestamp,
                    uvCoord = leftPlaneHit.textureCoord,
                    eye = "left",
                    hitObjects = leftPlaneHit.collider.name
                });
            }
        }
    }

    void DrawOnCorrectTexture(
        RaycastHit hit,
        Vector2 uv,
        Color color
    )
    {
        Texture2D currentTexture = null;

        Debug.Log(
            $"HIT OBJECT: {hit.collider.name} | TAG: {hit.collider.tag}"
        );

        if (hit.collider.CompareTag("Piano"))
        {
            currentTexture = keystexture;
        }
        else if (hit.collider.CompareTag("Cover")) 
        {
            currentTexture = covertexture;
        }
        else if (hit.collider.CompareTag("Sheet"))
        {
            currentTexture = sheettexture;
        }
        else
        {
            return;
        }

        int x = (int)(uv.x * currentTexture.width);
        int y = (int)(uv.y * currentTexture.height);

        x = Mathf.Clamp(x, 1, currentTexture.width - 2);
        y = Mathf.Clamp(y, 1, currentTexture.height - 2);

        int radius = 10;

        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                if (dx * dx + dy * dy <= radius * radius)
                {
                    int px = x + dx;
                    int py = y + dy;

                    if (px >= 0 && px < currentTexture.width &&
                        py >= 0 && py < currentTexture.height)
                    {
                        currentTexture.SetPixel(px, py, color);
                    }
                }
            }
        }

        currentTexture.Apply();
    }


    // Update is called once per frame
    void Update()
    {
       
    }

    void LoadCSV()
    {
        if (File.Exists(csvFilePath))
        {
            string[] lines = File.ReadAllLines(csvFilePath);

            for (int i = 1; i < lines.Length; i++)
            {
                string[] values = lines[i].Split(',');

                if (values.Length >= 13)
                {
                    float timestamp = float.Parse(values[0]);

                

                    bool valid = true;

                    valid &= float.TryParse(values[1], out float leftOrigin_x);
                    valid &= float.TryParse(values[2], out float leftOrigin_y);
                    valid &= float.TryParse(values[3], out float leftOrigin_z);

                    valid &= float.TryParse(values[4], out float leftDirection_x);
                    valid &= float.TryParse(values[5], out float leftDirection_y);
                    valid &= float.TryParse(values[6], out float leftDirection_z);

                    valid &= float.TryParse(values[7], out float rightOrigin_x);
                    valid &= float.TryParse(values[8], out float rightOrigin_y);
                    valid &= float.TryParse(values[9], out float rightOrigin_z);

                   

                    valid &= float.TryParse(values[10], out float rightDirection_x);
                    valid &= float.TryParse(values[11], out float rightDirection_y);
                    valid &= float.TryParse(values[12], out float rightDirection_z);

                    if (valid)
                    {
                        GazeInfo orientationInfo = new GazeInfo
                        {
                            timestamp = timestamp ,

                            leftOrigin = new Vector3(
                                -leftOrigin_x,
                                leftOrigin_y,
                                leftOrigin_z
                            ),

                            rightOrigin = new Vector3(
                                -rightOrigin_x,
                                rightOrigin_y,
                                rightOrigin_z
                            ),

                            leftDirection = new Vector3(
                                -leftDirection_x,
                                leftDirection_y,
                                leftDirection_z
                            ).normalized,

                            rightDirection = new Vector3(
                                -rightDirection_x,
                                rightDirection_y,
                                rightDirection_z
                            ).normalized
                        };

                        gazeOrientationInfos.Add(orientationInfo);
                    }
                    else
                    {
                        Debug.LogError("Invalid data");
                    }
                }
            }
        }
        else
        {
            Debug.LogError("CSV file not found: " + csvFilePath);
        }
    }

    IEnumerator UpdateOrientation()
    {
        float lastTimestamp = 0;

        foreach (var info in gazeOrientationInfos)
        {
            left_origin = info.leftOrigin;
            left_direction = info.leftDirection;

            right_origin = info.rightOrigin;
            right_direction = info.rightDirection;

            currentTimestamp = info.timestamp;

            float waitTime = Mathf.Max(0,info.timestamp - lastTimestamp);

            yield return new WaitForSeconds(waitTime);

            lastTimestamp = info.timestamp;
        }
    }
    void OnApplicationQuit()
    {
        // Model CSV 
        using (StreamWriter writer = new StreamWriter(modelHitCsvPath)
   )
        {
            writer.WriteLine(
                "timestamp,eye,object,u,v"
            );

            foreach (var hit in modelHitInfos)
            {
                writer.WriteLine(
                    $"{hit.timestamp}," +
                    $"{hit.eye}," +
                    $"{hit.hitObjects}," +
                    $"{hit.uvCoord.x}," +
                    $"{hit.uvCoord.y}"
                );
            }          
        }
        Debug.Log("Saved: " + modelHitCsvPath);


        // Plane CSV


        using (
            StreamWriter writer = new StreamWriter(planeHitCsvPath)
        )
        {
            writer.WriteLine(
                "timestamp,eye,object,u,v"
            );

            foreach (var hit in planeHitInfos)
            {
                writer.WriteLine(
                    $"{hit.timestamp}," +
                    $"{hit.eye}," +
                    $"{hit.hitObjects}," +
                    $"{hit.uvCoord.x}," +
                    $"{hit.uvCoord.y}"
                );
            }
        }

        Debug.Log("Saved: " + planeHitCsvPath);
    }
}



   
  

public class GazeHitInfo
{
    public float timestamp;
    public Vector2 uvCoord;
    public string eye;
    public string hitObjects;
}