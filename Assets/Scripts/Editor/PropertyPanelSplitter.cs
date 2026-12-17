using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Jobs > Split Property Panels
// Cada jogador precisa do seu painel de cartas. Se o P1 e o P2 apontam para o mesmo painel,
// cria uma cópia para o P2 e posiciona-a por baixo do dinheiro do P2 (com o mesmo offset que o P1 tem).
// Pode voltar a correr: não duplica se já estiver separado. Não mexe no enablePiper (o Piper crasha o Unity).
public static class PropertyPanelSplitter
{
    private const string MenuPath = "Jobs/Split Property Panels";
    private const string ScenePath = "Assets/Scenes/GameScene.unity";

    [MenuItem(MenuPath)]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (Apply(scene))
            EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log("Jobs: painéis de cartas verificados. Guarda a cena (Ctrl+S).");
    }

    // usado pelo Unity em modo batch: abre a cena, aplica e guarda
    public static void RunFromBatch()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Apply(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("PropertyPanelSplitter: cena guardada.");
    }

    static bool Apply(Scene scene)
    {
        UIManager ui = Object.FindFirstObjectByType<UIManager>(FindObjectsInactive.Include);
        if (ui == null)
        {
            Debug.LogError("PropertyPanelSplitter: não encontrei o UIManager na cena.");
            return false;
        }

        return SplitPanels(ui);
    }

    static bool SplitPanels(UIManager ui)
    {
        RectTransform p1Panel = ui.propertiesPanelP1 as RectTransform;
        RectTransform p2Panel = ui.propertiesPanelP2 as RectTransform;

        if (p1Panel == null || ui.moneyTextP1 == null || ui.moneyTextP2 == null)
        {
            Debug.LogError("PropertyPanelSplitter: falta o painel de cartas do P1 ou um dos textos de dinheiro.");
            return false;
        }

        if (p2Panel != null && p2Panel != p1Panel)
        {
            Debug.Log("PropertyPanelSplitter: os painéis do P1 e do P2 já estão separados.");
            return false;
        }

        RectTransform m1 = ui.moneyTextP1.rectTransform;
        RectTransform m2 = ui.moneyTextP2.rectTransform;

        GameObject copy = Object.Instantiate(p1Panel.gameObject, p1Panel.parent);
        Undo.RegisterCreatedObjectUndo(copy, "Split Property Panels");
        copy.name = "PropertiesPanelP2";

        RectTransform copyRect = copy.GetComponent<RectTransform>();
        // mesmo deslocamento em relação ao dinheiro: o painel do P2 fica onde o do P1 está em relação ao P1
        Vector3 moneyDelta = m2.position - m1.position;
        copyRect.position = p1Panel.position + moneyDelta;

        Undo.RecordObject(ui, "Link P2 Property Panel");
        ui.propertiesPanelP2 = copyRect;
        EditorUtility.SetDirty(ui);

        Debug.Log($"PropertyPanelSplitter: painel do P2 criado em {copyRect.position} (P1 em {p1Panel.position}).");
        return true;
    }
}
