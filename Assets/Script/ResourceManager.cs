using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

public class ResourceManager : UdonSharpBehaviour
{
    [UdonSynced]
    public float currentMoney = 1000f;

    [SerializeField] private TMPro.TextMeshProUGUI moneyText;

    public float[] electricLevels;
    public float[] satisfactionLevels;

    public void Initialize(int gridSizeSquared)
    {
        electricLevels = new float[gridSizeSquared];
        satisfactionLevels = new float[gridSizeSquared];

        for (int i = 0; i < gridSizeSquared; i++)
        {
            electricLevels[i] = 0f;
            satisfactionLevels[i] = 100f;
        }
    }

    public void AddMoney(float amount)
    {
        if (Networking.IsOwner(gameObject))
        {
            currentMoney += amount;
        }
    }

    public bool CanAfford(float cost)
    {
        return currentMoney >= cost;
    }

    public void Update()
    {
        if (moneyText != null)
        {
            moneyText.text = $"資金: {currentMoney:F2}G";
        }
    }
}