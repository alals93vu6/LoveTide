using System.Collections.Generic;

[System.Serializable]
public class RestaurantScoreResult
{
    public int totalCustomersServed;
    public int totalCustomersLeft;
    public int baseScore;
    public float multiplier = 1f;
    public int finalScore;
    public readonly List<RestaurantCustomerScore> customerScores = new List<RestaurantCustomerScore>();
}
