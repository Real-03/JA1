using UnityEngine;

// Lógica do painel de compra e melhorias. O aspeto vem do HousePurchaseView (criado pelo Jobs).
public class HousePurchaseUI
{
    public const int ClickNone = -1;
    public const int ClickBuy = 0;
    public const int ClickDecline = 1;
    public const int ClickUpgradeBase = 2;

    private readonly HousePurchaseView view;
    private readonly string[] upgradeLabels;
    private readonly int[] rowClicks;
    private int rowCount;
    private int pendingClick = ClickNone;

    public HousePurchaseUI(HousePurchaseView view, string[] labels)
    {
        this.view = view;
        upgradeLabels = labels;

        int needed = Mathf.Max(2, labels.Length + 1);
        if (view.rows == null || view.rows.Length < needed)
            Debug.LogError($"HousePurchaseUI: o painel tem {(view.rows == null ? 0 : view.rows.Length)} linhas e precisa de {needed}. Corre Jobs > Build House Purchase UI.");

        int count = view.rows == null ? 0 : view.rows.Length;
        rowClicks = new int[count];

        for (int i = 0; i < count; i++)
        {
            int row = i;
            if (view.rows[i].button != null)
                view.rows[i].button.onClick.AddListener(() => ClickRow(row));
        }

        view.gameObject.SetActive(false);
    }

    public void Show(bool visible)
    {
        view.gameObject.SetActive(visible);
    }

    public int TakeClick()
    {
        int click = pendingClick;
        pendingClick = ClickNone;
        return click;
    }

    public void ShowBuy(string titleText, string infoText, bool buyFocused)
    {
        view.SetHeader(titleText, infoText);

        SetRows(
            new[] { ClickBuy, ClickDecline },
            new[]
            {
                buyFocused ? "> Comprar <" : "Comprar",
                buyFocused ? "Nao comprar" : "> Nao comprar <"
            },
            new[] { buyFocused, !buyFocused });

        view.SetHint("Setas: escolher     Enter: confirmar");
    }

    public void ShowUpgrades(string titleText, string infoText, bool[] chosen)
    {
        view.SetHeader(titleText, infoText);

        int n = upgradeLabels.Length;
        int[] codes = new int[n + 1];
        string[] texts = new string[n + 1];
        bool[] highlighted = new bool[n + 1];

        for (int i = 0; i < n; i++)
        {
            codes[i] = ClickUpgradeBase + i;
            texts[i] = (chosen[i] ? "[x] " : "[ ] ") + (i + 1) + ".  " + upgradeLabels[i];
            highlighted[i] = chosen[i];
        }

        codes[n] = ClickBuy;   // "Confirmar" usa o mesmo código que a compra
        texts[n] = "Confirmar";

        SetRows(codes, texts, highlighted);
        view.SetHint("Teclas 1 a 4: melhorias     Enter: confirmar");
    }

    void SetRows(int[] codes, string[] texts, bool[] highlighted)
    {
        rowCount = codes.Length;

        for (int i = 0; i < rowClicks.Length; i++)
        {
            bool on = i < rowCount;
            if (on) rowClicks[i] = codes[i];

            view.SetRow(i, on ? texts[i] : "", on, on && highlighted[i]);
        }
    }

    void ClickRow(int row)
    {
        if (row < rowCount)
            pendingClick = rowClicks[row];
    }
}
