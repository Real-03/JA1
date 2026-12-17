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

    [Header("Cartas das casas compradas (Art/UI/Cards, ordem: Azul, Castanho, Verde, Azul claro, Laranja, Rosa, Vermelho, Amarelo)")]
    public Sprite[] cardSprites;
    public Vector2 cardSize = new Vector2(72f, 96f);
    // passo entre cartas: menor que o retângulo porque o sprite tem margens transparentes
    public Vector2 cardStep = new Vector2(30f, 10f);
    // ajuste fino da posição do primeiro cartão (em unidades do painel).
    // x: -0.34 * largura compensa a margem transparente do sprite, para a carta visível ficar alinhada com o texto do dinheiro
    public Vector2 cardOffset = new Vector2(-24f, 0f);
    public float cardOffsetBelowMoney = 20f;

    // o primeiro Image de cada painel é o modelo; cada casa comprada gera uma carta a partir dele
    private readonly Dictionary<Transform, GameObject> cardTemplates = new Dictionary<Transform, GameObject>();
    private readonly Dictionary<Transform, List<GameObject>> shownCards = new Dictionary<Transform, List<GameObject>>();

    // groups: índice do grupo de cor de cada casa comprada (ver cardSprites)
    public void SetOwnedCards(int playerNum, int[] groups)
    {
        Transform panel = playerNum == 1 ? propertiesPanelP1 : propertiesPanelP2;
        if (panel == null) return;

        GameObject template = GetCardTemplate(panel);
        if (template == null) return;

        if (!shownCards.TryGetValue(panel, out List<GameObject> shown))
        {
            shown = new List<GameObject>();
            shownCards[panel] = shown;
        }

        foreach (GameObject old in shown)
            if (old != null) Destroy(old);
        shown.Clear();

        // origem: canto superior esquerdo, por baixo do texto de dinheiro deste jogador (coordenadas locais do painel)
        TMP_Text money = playerNum == 1 ? moneyTextP1 : moneyTextP2;
        Vector2 origin = Vector2.zero;
        if (money != null)
        {
            Vector3[] corners = new Vector3[4];
            money.rectTransform.GetWorldCorners(corners);
            Vector3 bottomLeft = panel.InverseTransformPoint(corners[0]);
            origin = new Vector2(bottomLeft.x, bottomLeft.y - cardOffsetBelowMoney);
        }
        Vector2 size = cardSize;

        // uma coluna por cor, pela ordem em que as cores apareceram; as casas da mesma cor empilham-se para baixo
        int[] columnOf = new int[cardSprites != null ? cardSprites.Length : 0];
        int[] rowOf = new int[columnOf.Length];
        for (int c = 0; c < columnOf.Length; c++) columnOf[c] = -1;
        List<int> columnGroups = new List<int>();

        for (int i = 0; i < groups.Length; i++)
        {
            int group = groups[i];
            if (cardSprites == null || group < 0 || group >= cardSprites.Length || cardSprites[group] == null)
            {
                Debug.LogWarning($"UIManager: falta o sprite da carta do grupo {group} (Card Sprites no UIManager).");
                continue;
            }

            GameObject card = Instantiate(template, panel);
            card.name = "OwnedCard";
            card.SetActive(true);

            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            rt.localScale = Vector3.one;
            rt.sizeDelta = size;

            if (columnOf[group] < 0)
            {
                columnOf[group] = columnGroups.Count;
                columnGroups.Add(group);
            }
            int col = columnOf[group];
            int row = rowOf[group]++;
            rt.anchoredPosition = origin + cardOffset + new Vector2(col * cardStep.x, -row * cardStep.y);

            Image img = card.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = cardSprites[group];
                img.color = Color.white;
                img.preserveAspect = false;
                img.raycastTarget = false;
            }

            shown.Add(card);
        }
    }

    GameObject GetCardTemplate(Transform panel)
    {
        if (cardTemplates.TryGetValue(panel, out GameObject template))
            return template;

        List<Image> images = new List<Image>();
        CollectCards(panel, images);
        if (images.Count == 0)
        {
            Debug.LogWarning($"UIManager: o painel '{panel.name}' não tem nenhuma carta de modelo.");
            return null;
        }

        template = images[0].gameObject;
        // os cartões de exemplo da cena ficam escondidos: as cartas reais são criadas a partir do modelo
        foreach (Image img in images)
            img.gameObject.SetActive(false);

        cardTemplates[panel] = template;
        return template;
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