using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RESTART : MonoBehaviour
{
    [SerializeField] private Transform RestartObject;
    [SerializeField] private Transform StartPoint;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartObject.transform.rotation = Quaternion.Euler(0,0,0);
            RestartObject.transform.position = StartPoint.position;
        }
    }
}
