using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
public class EEG_Cap_Orientation : MonoBehaviour
{
    public string csvFilePath;
    public Transform targetObject;

    // Start is called before the first frame update
    void Start()
    {
        LoadCSV();

        foreach (EEGCapInfo orientationInfo in eegCapInfos)
        {
            print(orientationInfo);
        }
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

                    float xRot = float.Parse(values[4]);
                    float yRot = float.Parse(values[5]);
                    float zRot = float.Parse(values[6]);
                    float wRot = float.Parse(values[7]);

                    Quaternion rawRotation = new Quaternion(-yRot, -zRot, xRot, wRot);
                    Vector3 forward = rawRotation * Vector3.forward;
                    Vector3 up = rawRotation * Vector3.up;

                    // Check if head is upside down or facing backward
                    bool isUpsideDown = Vector3.Dot(up, Vector3.up) < 0f;
                    bool isBackwards = Vector3.Dot(forward, Vector3.forward) < 0f;
                    Quaternion correctedRotation = rawRotation;

                    if (isBackwards)
                    {
                        //from backward to forward
                        correctedRotation *= Quaternion.Euler(0f, 180f, 0f);
                    }

                    // Fix upside down by rotating around Z
                    if (isUpsideDown)
                    {
                        correctedRotation *= Quaternion.Euler(0f, 0f, 180f); 
                    }

                    EEGCapInfo orientationInfo = new EEGCapInfo
                    {
                        timestamp = timestamp - firstTimestamp,
                        //from vicon, flip xyz to yzx
                        position = new Vector3(yPos, zPos, -xPos),
                        //from vicon, flip xyz to yzx
                        rotation = correctedRotation
                       

                    }; 


                    /*EEGCapInfo orientationInfo = new EEGCapInfo
                    {
                        timestamp = timestamp - firstTimestamp,
                        //from vicon, flip xyz to yzx
                        position = new Vector3(yPos, zPos, -xPos),
                        //incorrect position
                        //position = new Vector3(-zPos, yPos, xPos),

                        //from vicon, flip xyz to yzx
                        rotation = new Quaternion(-yRot, -zRot, xRot, wRot)

                        //rotation = new Quaternion(yRot, zRot, xRot, wRot)

                        //incorrect rotation
                        //rotation = new Quaternion(-zRot, yRot, xRot, wRot)

                    };*/


                    eegCapInfos.Add(orientationInfo);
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
        foreach (var orientationInfo in eegCapInfos)
        {
            if (targetObject != null)
            {
                if (orientationInfo.position != new Vector3(0, 0, 0))
                {
                    targetObject.position = orientationInfo.position;
                    targetObject.rotation = orientationInfo.rotation;
                }
                yield return new WaitForSeconds(orientationInfo.timestamp - lastTimestamp);
                lastTimestamp = orientationInfo.timestamp;
            }
        }
    }


    private List<EEGCapInfo> eegCapInfos = new List<EEGCapInfo>();
 
}
