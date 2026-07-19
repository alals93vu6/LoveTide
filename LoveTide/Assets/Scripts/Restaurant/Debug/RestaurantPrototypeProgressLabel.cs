using UnityEngine;

[RequireComponent(typeof(TextMesh))]
public class RestaurantPrototypeProgressLabel : MonoBehaviour
{
    public Transform sourceRoot;
    public string baseText;

    private TextMesh label;
    private IRestaurantProgressSource progressSource;

    private void Awake()
    {
        label = GetComponent<TextMesh>();
        if (sourceRoot == null && transform.parent != null)
        {
            sourceRoot = transform.parent;
        }

        if (string.IsNullOrEmpty(baseText) && label != null)
        {
            baseText = label.text;
        }

        progressSource = FindProgressSource();
    }

    private void Update()
    {
        if (label == null)
        {
            return;
        }

        if (progressSource == null)
        {
            progressSource = FindProgressSource();
        }

        if (progressSource == null)
        {
            label.text = baseText;
            return;
        }

        label.text = baseText + "\n" + progressSource.ProgressLabel;
    }

    private IRestaurantProgressSource FindProgressSource()
    {
        if (sourceRoot == null)
        {
            return null;
        }

        Component[] components = sourceRoot.GetComponents<Component>();
        for (int i = 0; i < components.Length; i++)
        {
            IRestaurantProgressSource source = components[i] as IRestaurantProgressSource;
            if (source != null)
            {
                return source;
            }
        }

        return null;
    }
}
