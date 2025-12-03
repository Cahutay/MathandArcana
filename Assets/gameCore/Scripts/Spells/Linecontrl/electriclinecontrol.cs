using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class electriclinecontrol : MonoBehaviour
{
    private LineRenderer lineRenderer;

    [SerializeField]
    private Texture[] textures;

    private int animationStep;

    [SerializeField]
    private float fps = 30f;

    private float fpscounter;

    void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
    }

    void Update()
    {
        fpscounter += Time.deltaTime;
        if (fpscounter >= 1f / fps)
        {
            fpscounter = 0f;
            animationStep++;
            if (animationStep >= textures.Length)
            {
                animationStep = 0;
            }
            lineRenderer.material.SetTexture("_MainTex", textures[animationStep]);
        }
    }
}