[System.Serializable]
public class RestaurantCustomerScore
{
    public string customerId;
    public int serviceScore;
    public int foodScore;
    public int bonusScore;
    public int penaltyScore;

    public int TotalScore
    {
        get { return serviceScore + foodScore + bonusScore - penaltyScore; }
    }
}
