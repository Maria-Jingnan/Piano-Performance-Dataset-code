using UnityEngine;
using System.Collections.Generic;
using System.IO;

public class MarkerPlaybackAndPathLength : MonoBehaviour
{
    [Header("CSV Settings")]
    public string csvFilePath; // CSV to load
    public string exportFileName; // name for path length CSV

    [Header("Playback Settings")]
    public GameObject[] markerObjects; // all marker spheres in scene
    public bool enablePlayback = true;

    [Header("Path Length Settings")]
    public List<Transform> fingertipObjects; // fingertip objects for path length

    private List<string> markerNames = new List<string>();
    private List<float> timestamps = new List<float>();
    private List<Vector3[]> markerFrames = new List<Vector3[]>();
    private Dictionary<string, Vector3> lastPositions = new Dictionary<string, Vector3>();
    private Dictionary<string, float> pathLengths = new Dictionary<string, float>();

    private float elapsed = 0f;
    private int frameIndex = 0;

    void Start()
    {
        LoadCsv();
        InitPathLengths();
    }

    void Update()
    {
        if (!enablePlayback || frameIndex >= markerFrames.Count - 1) return;

        elapsed += Time.deltaTime;

        while (frameIndex < timestamps.Count - 1 && elapsed >= timestamps[frameIndex + 1])
        {
            frameIndex++;
            ApplyFrame(frameIndex);
            Debug.Log($"Frame: {frameIndex}, Timestamp: {timestamps[frameIndex]:F6}");
        }
    }

    void LoadCsv()
    {
        if (!File.Exists(csvFilePath))
        {
            Debug.LogError($"CSV file not found: {csvFilePath}");
            return;
        }

        markerNames.Clear();
        timestamps.Clear();
        markerFrames.Clear();

        string[] lines = File.ReadAllLines(csvFilePath);

        // parse header
        string[] headers = lines[0].Split(',');
        for (int i = 1; i < headers.Length; i += 3)
        {
            string fullLabel = headers[i].Trim();
            string markerName = fullLabel.Split('_')[0];
            markerNames.Add(markerName);
        }

        // assign marker names to objects
        for (int i = 0; i < markerObjects.Length; i++)
        {
            if (markerObjects[i] == null) continue;

            string markerNameCsv = markerNames[i];
            markerObjects[i].name = markerNameCsv;
        }

        // read frames
        float firstTimestamp = -1f;
        for (int i = 1; i < lines.Length; i++)
        {
            string[] values = lines[i].Split(',');
            if (values.Length < 4) continue;

            float timestamp = float.Parse(values[0]);
            if (firstTimestamp < 0f) firstTimestamp = timestamp;
            timestamps.Add(timestamp - firstTimestamp);

            int numMarkers = (values.Length - 1) / 3;
            Vector3[] markers = new Vector3[numMarkers];

            for (int j = 0; j < numMarkers; j++)
            {
                int idx = 1 + j * 3;
                float x = float.Parse(values[idx]);
                float y = float.Parse(values[idx + 1]);
                float z = float.Parse(values[idx + 2]);
                markers[j] = new Vector3(y, z, -x); // adjust axis if needed
            }
            markerFrames.Add(markers);
        }
    }

    void InitPathLengths()
    {
        lastPositions.Clear();
        pathLengths.Clear();

        foreach (var tip in fingertipObjects)
        {
            pathLengths[tip.name] = 0f;
            if (markerNames.Contains(tip.name))
            {
                int idx = markerNames.IndexOf(tip.name);
                if (markerFrames.Count > 0) lastPositions[tip.name] = markerFrames[0][idx];
            }
        }
    }

    void ApplyFrame(int idx)
    {
        Vector3[] frame = markerFrames[idx];

        for (int i = 0; i < markerObjects.Length; i++)
        {
            markerObjects[i].transform.position = frame[i];
        }

        // update path lengths
        foreach (var tip in fingertipObjects)
        {
            if (!markerNames.Contains(tip.name)) continue;
            int markerIdx = markerNames.IndexOf(tip.name);
            Vector3 newPos = frame[markerIdx];

            float dist = Vector3.Distance(lastPositions[tip.name], newPos);
            pathLengths[tip.name] += dist;
            lastPositions[tip.name] = newPos;
        }
    }

    [ContextMenu("Export Path Lengths To CSV")]
    public void ExportPathLengthsToCSV()
    {
        if (markerFrames.Count == 0)
        {
            Debug.LogWarning("No marker frames loaded. Cannot export path lengths.");
            return;
        }

        string filePath = Path.Combine(Application.dataPath, exportFileName);
        using (StreamWriter writer = new StreamWriter(filePath))
        {
            writer.WriteLine("Fingertip,PathLength");

            foreach (var tip in fingertipObjects)
            {
                if (!pathLengths.ContainsKey(tip.name)) continue;
                float roundedDistance = Mathf.Round(pathLengths[tip.name] * 10f) / 10f;
                writer.WriteLine($"{tip.name},{roundedDistance}");


            }
        }
        Debug.Log($"Path lengths exported to: {filePath}");
    }

    void OnApplicationQuit()
    {
        ExportPathLengthsToCSV();
    }
}
