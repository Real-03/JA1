using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Jobs > Build House Purchase UI
// Monta o painel de compra e melhorias dentro do housePanel da casa, com a fonte LiberationSans SDF
// e um fundo, e liga-o ao BoardTurnManager. Pode voltar a correr: reconstrói o painel do zero.
// Fundo: se existir Assets/UI/HousePurchaseBackground.png (a tua imagem), é usado; senão é gerado um gradiente.
public static class HousePurchaseUIBuilder
{
    private const string MenuPath = "Jobs/Build House Purchase UI";
    private const string ViewName = "HousePurchaseView";
    private const string FontName = "LiberationSans SDF";
    private const string BackgroundAsset = "Assets/UI/HousePurchaseBackground.png";
    private const int RowCount = 5;

    private static readonly Vector2 PanelSize = new Vector2(1000f, 600f);
    private static readonly Color TextColor = new Color(0.96f, 0.97f, 1f, 1f);
    private static readonly Color MutedColor = new Color(0.72f, 0.78f, 0.9f, 1f);
    private static readonly Color GoldColor = new Color(1f, 0.8f, 0.25f, 1f);
    private static readonly Color HighlightColor = new Color(1f, 0.8f, 0.25f, 0.16f);
    private static readonly Color ClearColor = new Color(0f, 0f, 0f, 0f);

    [MenuItem(MenuPath)]
    public static void Build()
    {
        BoardTurnManager board = Object.FindFirstObjectByType<BoardTurnManager>(FindObjectsInactive.Include);
        if (board == null || board.ui == null || board.ui.housePanel == null)
        {
            EditorUtility.DisplayDialog("Jobs", "Não encontrei um BoardTurnManager com o UIManager e o housePanel ligados nesta cena.", "OK");
            return;
        }

        TMP_FontAsset font = FindFont();
        Sprite background = EnsureBackground();

        Transform parent = board.ui.housePanel.transform;
        Transform old = parent.Find(ViewName);
        if (old != null)
            Undo.DestroyObjectImmediate(old.gameObject);

        GameObject root = new GameObject(ViewName, typeof(RectTransform), typeof(HousePurchaseView));
        Undo.RegisterCreatedObjectUndo(root, "Build House Purchase UI");

        RectTransform rootRect = root.GetComponent<RectTransform>();
        Place(rootRect, parent, Vector2.zero, PanelSize);

        HousePurchaseView view = root.GetComponent<HousePurchaseView>();

        // fundo
        view.background = MakeImage(rootRect.transform, "Background", Vector2.zero, PanelSize, Color.white, background, false);

        // cabeçalho
        view.title = MakeText(rootRect.transform, "Title", new Vector2(0f, 200f), new Vector2(940f, 60f), 48f, font, TextColor, FontStyles.Bold);
        MakeImage(rootRect.transform, "Accent", new Vector2(0f, 160f), new Vector2(160f, 3f), GoldColor, null, false);
        view.info = MakeText(rootRect.transform, "Info", new Vector2(0f, 125f), new Vector2(940f, 44f), 28f, font, MutedColor, FontStyles.Normal);

        // linhas clicáveis (cada uma tem fundo de destaque e texto)
        view.rows = new HousePurchaseView.Row[RowCount];
        for (int i = 0; i < RowCount; i++)
        {
            Vector2 pos = new Vector2(0f, 45f - i * 56f);
            Vector2 size = new Vector2(940f, 50f);

            Image rowImage = MakeImage(rootRect.transform, "Row" + i, pos, size, ClearColor, null, true);
            Button button = rowImage.gameObject.AddComponent<Button>();
            button.targetGraphic = rowImage;
            button.transition = Selectable.Transition.None;

            Image highlight = MakeImage(rowImage.transform, "Highlight", Vector2.zero, size, HighlightColor, null, false);
            highlight.enabled = false;

            TMP_Text label = MakeText(rowImage.transform, "Label", Vector2.zero, size, 34f, font, TextColor, FontStyles.Normal);

            view.rows[i] = new HousePurchaseView.Row { button = button, highlight = highlight, label = label };
        }

        // dica
        view.hint = MakeText(rootRect.transform, "Hint", new Vector2(0f, -255f), new Vector2(940f, 40f), 24f, font, MutedColor, FontStyles.Normal);

        // conteúdo de exemplo para veres o painel na cena (em jogo é substituído pelo HousePurchaseUI)
        view.SetHeader("Casa 5 disponivel", "Preco de compra: 2,000 EUR        Renda: 25,000 EUR");
        view.SetRow(0, "> Comprar <", true, true);
        view.SetRow(1, "Nao comprar", true, false);
        for (int i = 2; i < RowCount; i++)
            view.SetRow(i, "", false, false);
        view.SetHint("Setas: escolher     Enter: confirmar");

        Undo.RecordObject(board, "Link House Purchase UI");
        board.purchaseView = view;
        EditorUtility.SetDirty(board);
        EditorSceneManager.MarkSceneDirty(root.scene);

        Debug.Log("Jobs: painel de compra criado e ligado ao BoardTurnManager. Guarda a cena (Ctrl+S).");
    }

    static TMP_FontAsset FindFont()
    {
        string[] guids = AssetDatabase.FindAssets(FontName + " t:TMP_FontAsset");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == FontName)
                return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        }

        Debug.LogWarning($"Jobs: não encontrei a fonte '{FontName}' no projeto; a usar a fonte por defeito do TMP.");
        return TMP_Settings.defaultFontAsset;
    }

    static Sprite EnsureBackground()
    {
        string absolute = Path.GetFullPath(Path.Combine(Application.dataPath, "..", BackgroundAsset));
        if (!File.Exists(absolute))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(absolute));
            WriteBackgroundPng(absolute);
        }

        AssetDatabase.ImportAsset(BackgroundAsset);

        TextureImporter importer = AssetImporter.GetAtPath(BackgroundAsset) as TextureImporter;
        if (importer != null && importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundAsset);
    }

    // Gradiente azul-escuro com vinheta e uma borda dourada fina.
    static void WriteBackgroundPng(string absolutePath)
    {
        const int w = 512;
        const int h = 512;
        const int border = 3;

        Color top = new Color(0.086f, 0.106f, 0.2f, 1f);
        Color bottom = new Color(0.031f, 0.04f, 0.09f, 1f);
        Color edge = new Color(0.85f, 0.65f, 0.25f, 1f);

        Color[] pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        {
            float ty = y / (float)(h - 1);
            for (int x = 0; x < w; x++)
            {
                float tx = x / (float)(w - 1);
                float dx = tx - 0.5f;
                float dy = ty - 0.5f;
                float vignette = Mathf.Clamp01(1f - (dx * dx + dy * dy) * 2.2f);

                Color c = Color.Lerp(bottom, top, ty) * Mathf.Lerp(0.6f, 1f, vignette);

                bool onBorder = x < border || x >= w - border || y < border || y >= h - border;
                if (onBorder)
                    c = Color.Lerp(c, edge, 0.7f);

                c.a = 0.96f;
                pixels[y * w + x] = c;
            }
        }

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels(pixels);
        tex.Apply();
        File.WriteAllBytes(absolutePath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    static void Place(RectTransform rt, Transform parent, Vector2 position, Vector2 size)
    {
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    static Image MakeImage(Transform parent, string name, Vector2 position, Vector2 size, Color color, Sprite sprite, bool raycast)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Place(go.GetComponent<RectTransform>(), parent, position, size);

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    static TMP_Text MakeText(Transform parent, string name, Vector2 position, Vector2 size, float fontSize, TMP_FontAsset font, Color color, FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        Place(go.GetComponent<RectTransform>(), parent, position, size);

        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.enableWordWrapping = true;
        t.raycastTarget = false;
        t.text = "";
        return t;
    }
}
