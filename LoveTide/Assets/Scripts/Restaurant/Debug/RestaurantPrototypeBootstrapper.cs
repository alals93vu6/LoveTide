using UnityEngine;

public class RestaurantPrototypeBootstrapper : MonoBehaviour
{
    public bool buildOnStart = true;
    public bool destroyBootstrapperAfterBuild;

    private void Start()
    {
        if (!buildOnStart)
        {
            return;
        }

        RestaurantPrototypeFactory.CreatePrototypeWorld();

        if (destroyBootstrapperAfterBuild)
        {
            Destroy(gameObject);
        }
    }
}
