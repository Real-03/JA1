using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    [Header("Dice UI")]
    public GameObject dicePanel;
    public TMP_Text diceText;

    [Header("House UI")]
    public GameObject housePanel;
    public TMP_Text houseText;
    public Button buyButton;
    public Button declineButton;

    [Header("Money UI")]
    public TMP_Text moneyTextP1;
    public TMP_Text moneyTextP2;

    [Header("Game Over UI")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverText;

    public void UpdateMoneyUI(int p1Money, int p2Money)
    {
        moneyTextP1.text = $"P1: {p1Money} EUR";
        moneyTextP2.text = $"P2: {p2Money} EUR";
    }

    public void ShowDice(int value)
    {
        dicePanel.SetActive(true);
        diceText.text = $"Dice roll: {value}";
    }

    public void ShowGameOver(string winnerName)
    {
        gameOverPanel.SetActive(true);
        gameOverText.text = $"{winnerName} wins!";
    }
}