using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FingerPathlength : MonoBehaviour
{
    public float totalDistance = 0f;
    private Vector3 lastPosition;
    private bool hasStarted = false;

    void LateUpdate()
    {
        if (!hasStarted)
        {
            lastPosition = transform.position;
            hasStarted = true;
            return;
        }

        float distance = Vector3.Distance(transform.position, lastPosition);
        totalDistance += distance;
        lastPosition = transform.position;
    }

    public void Reset()
    {
        totalDistance = 0f;
        hasStarted = false;
    }

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }
}

  
