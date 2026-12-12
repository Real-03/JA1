using System.Collections.Generic;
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

    [Header("Painéis de cartas (os que já existem na cena, abaixo do dinheiro)")]
    public Transform propertiesPanelP1;
    public Transform propertiesPanelP2;

    [Header("Game Over UI")]
    public GameObject gameOverPanel;
    public TMP_Text gameOverText;

    public void UpdateMoneyUI(int p1Money, int p2Money)
    {
        moneyTextP1.text = $"P1: {p1Money} EUR";
        moneyTextP2.text = $"P2: {p2Money} EUR";
    }

    public void SetOwnedCards(int playerNum, Color[] ownedColors)
    {
        Transform panel = playerNum == 1 ? propertiesPanelP1 : propertiesPanelP2;
        if (panel == null) return;

        List<Image> cards = new List<Image>();
        CollectCards(panel, cards);

        List<Color> palette = new List<Color>();
        List<int> cardGroup = new List<int>();
        foreach (Image card in cards)
            cardGroup.Add(FindOrAdd(palette, card.color));

        if (palette.Count == 0)
        {
            Debug.LogWarning($"UIManager: o painel de cartas do jogador {playerNum} não tem cartas.");
            return;
        }

        int[] owned = new int[palette.Count];
        foreach (Color c in ownedColors)
        {
            int idx = NearestIndex(palette, c);
            if (idx >= 0) owned[idx]++;
        }

        for (int g = 0; g < palette.Count; g++)
        {
            int shown = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                if (cardGroup[i] != g) continue;

                bool visible = shown < owned[g];
                cards[i].gameObject.SetActive(visible);
                if (visible) shown++;
            }

            if (owned[g] > shown)
                Debug.LogWarning($"UIManager: o jogador {playerNum} tem {owned[g]} propriedades da cor {palette[g]}, mas o painel só tem {shown} cartas dessa cor.");
        }
    }

    static void CollectCards(Transform parent, List<Image> result)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            Image img = child.GetComponent<Image>();
            if (img != null) result.Add(img);
            else CollectCards(child, result);
        }
    }

    static int FindOrAdd(List<Color> palette, Color c)
    {
        int i = NearestIndex(palette, c);
        if (i >= 0 && ColorDistance(palette[i], c) < 0.0025f) return i;

        palette.Add(c);
        return palette.Count - 1;
    }

    static int NearestIndex(List<Color> palette, Color c)
    {
        int best = -1;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < palette.Count; i++)
        {
            float d = ColorDistance(palette[i], c);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = i;
            }
        }
        return best;
    }

    static float ColorDistance(Color a, Color b)
    {
        float dr = a.r - b.r;
        float dg = a.g - b.g;
        float db = a.b - b.b;
        return dr * dr + dg * dg + db * db;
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