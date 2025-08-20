using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PathNodeAnimation : MonoBehaviour
{
    public float pulseSpeed = 2f;
    public float minScale = 0.8f;
    public float maxScale = 1.2f;

    void Update()
    {
        float scale = Mathf.Lerp(minScale, maxScale,
            (Mathf.Sin(Time.time * pulseSpeed) + 1f) / 2f);
        transform.localScale = Vector3.one * scale * 0.3f;
    }
}