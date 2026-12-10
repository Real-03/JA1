using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Visual do painel de compra. Criado na cena por Jobs > Build House Purchase UI.
// Não tem lógica de jogo: só mostra o que o HousePurchaseUI pede.
public class HousePurchaseView : MonoBehaviour
{
    [System.Serializable]
    public class Row
    {
        public Button button;
        public Image highlight;
        public TMP_Text label;
    }

    [Header("Referências (preenchidas pelo Jobs)")]
    public Image background;
    public TMP_Text title;
    public TMP_Text info;
    public TMP_Text hint;
    public Row[] rows;

    [Header("Cores")]
    public Color textColor = new Color(0.96f, 0.97f, 1f, 1f);
    public Color selectedTextColor = new Color(1f, 0.85f, 0.4f, 1f);
    public Color highlightColor = new Color(1f, 0.8f, 0.25f, 0.16f);

    public void SetHeader(string titleText, string infoText)
    {
        if (title != null) title.text = titleText;
        if (info != null) info.text = infoText;
    }

    public void SetHint(string hintText)
    {
        if (hint != null) hint.text = hintText;
    }

    public void SetRow(int index, string text, bool visible, bool highlighted)
    {
        if (rows == null || index < 0 || index >= rows.Length) return;

        Row row = rows[index];
        if (row.button != null) row.button.gameObject.SetActive(visible);
        if (!visible) return;

        if (row.label != null)
        {
            row.label.text = text;
            row.label.color = highlighted ? selectedTextColor : textColor;
        }

        if (row.highlight != null)
        {
            row.highlight.color = highlightColor;
            row.highlight.enabled = highlighted;
        }
    }
}
