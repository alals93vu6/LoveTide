using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Fishing_PromptText : MonoBehaviour
{
    [SerializeField] private Text promptText;
    [SerializeField] private float fadeSpeed = 1f;
    [SerializeField] private float minAlpha = 0.7f;

    void Awake()
    {
        if (promptText == null)
        {
            promptText = GetComponent<Text>();
        }
    }

    void Update()
    {
        if (promptText == null) return;

        float alpha = minAlpha + Mathf.PingPong(Time.time * fadeSpeed, 1f - minAlpha);
        Color c = promptText.color;
        c.a = alpha;
        promptText.color = c;
    }
}
