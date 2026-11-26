using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

public class GlassesPositionController : MonoBehaviour
{

    public string csvFilePath;
    public Transform targetObject;
    public bool useGyroscope;

    // Start is called before the first frame update
    void Start()
    {
        LoadCSV();

        //foreach (GlassesOrientationInfo positionInfo in glassesPositionInfos)
        //{
        //    print(positionInfo);
        //}
        print("are u ok");
        StartCoroutine(UpdateOrientation());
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

            float firstTimestamp = -1;

            for (int i = 1; i < lines.Length; i++) // Skip header
            {
                string[] values = lines[i].Split(',');
                if (values.Length >= 8)
                {
                    float timestamp = float.Parse(values[0]);
                    if (firstTimestamp == -1)
                    {
                        firstTimestamp = timestamp;
                    }

                    float xPos = float.Parse(values[1]);
                    float yPos = float.Parse(values[2]);
                    float zPos = float.Parse(values[3]);


                    Quaternion Rot;
                    if (useGyroscope) {

                        float xRot = float.Parse(values[8]);
                        float yRot = float.Parse(values[9]);
                        float zRot = float.Parse(values[10]);
                        Rot = Quaternion.Euler(xRot, yRot, zRot);
                    }
                    else
                    {
                        float xRot = float.Parse(values[4]);
                        float yRot = float.Parse(values[5]);
                        float zRot = float.Parse(values[6]);
                        float wRot = float.Parse(values[7]);
                        Rot = new Quaternion(yRot, zRot, -xRot, wRot);
                    }

                    GlassesOrientationInfo positionInfo = new GlassesOrientationInfo
                    {
                        timestamp = timestamp - firstTimestamp,
                        position = new Vector3(yPos, zPos, -xPos),
                        rotation = Rot 
                    };

                    glassesPositionInfos.Add(positionInfo);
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
        foreach (var positionInfo in glassesPositionInfos)
        {

            if (targetObject != null)
            {
                if (positionInfo.position != new Vector3(0, 0, 0)) {
                    
                    //targetObject.localPosition = targetObject.parent.InverseTransformPoint(positionInfo.position);
                    //targetObject.localPosition = targetObject.parent.position;
                    targetObject.parent.position = positionInfo.position;
                    //targetObject.position = positionInfo.position;
                    targetObject.localRotation = positionInfo.rotation;
                    print(positionInfo.rotation);
                }
                yield return new WaitForSeconds(positionInfo.timestamp - lastTimestamp);
                lastTimestamp = positionInfo.timestamp;
            }
        }
    }

    private List<GlassesOrientationInfo> glassesPositionInfos = new List<GlassesOrientationInfo>();
}
