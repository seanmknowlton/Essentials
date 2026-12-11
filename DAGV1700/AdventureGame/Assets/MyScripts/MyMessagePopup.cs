using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Shows a short message on screen (like "JUMP BOOST!"), then fades it out.
/// Put this on a TextMeshPro text on the Canvas and call Show("your text")
/// from any Inspector event (a trigger, a match event, a button...).
/// </summary>
[RequireComponent(typeof(TextMeshProUGUI))]
public class MyMessagePopup : MonoBehaviour
{
    [Tooltip("Seconds the message stays fully visible.")]
    public float showTime = 2f;

    [Tooltip("Seconds it takes to fade out.")]
    public float fadeTime = 0.5f;

    private TextMeshProUGUI label;
    private Coroutine routine;

    private void Awake()
    {
        label = GetComponent<TextMeshProUGUI>();
        label.alpha = 0f;
    }

    /// <summary>Shows the message, replacing any message already on screen.</summary>
    public void Show(string message)
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(ShowRoutine(message));
    }

    private IEnumerator ShowRoutine(string message)
    {
        label.text = message;
        label.alpha = 1f;
        yield return new WaitForSecondsRealtime(showTime);

        var timer = 0f;
        while (timer < fadeTime)
        {
            timer += Time.unscaledDeltaTime;
            label.alpha = 1f - timer / fadeTime;
            yield return null;
        }
        label.alpha = 0f;
        routine = null;
    }
}
