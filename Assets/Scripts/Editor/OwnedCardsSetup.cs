using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Jobs > Setup Owned Cards
// Liga os oito sprites de Art/UI/Cards ao UIManager (Card Sprites), pela mesma ordem dos grupos de cor
// do BoardTurnManager (Azul, Castanho, Verde, Azul claro, Laranja, Rosa, Vermelho, Amarelo).
public static class OwnedCardsSetup
{
    private const string ScenePath = "Assets/Scenes/GameScene.unity";
    private const string CardFolder = "Assets/Art/UI/Cards/";

    private static readonly string[] CardAssets =
    {
        "BlueCard", "BrownCard", "GreenCard", "LightBlueCard", "OrangeCard", "PinkCard", "RedCard", "YellowCard"
    };

    [MenuItem("Jobs/Setup Owned Cards")]
    public static void Run()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (Apply(scene))
            EditorSceneManager.MarkSceneDirty(scene);

        Debug.Log("Jobs: sprites das cartas ligados ao UIManager. Guarda a cena (Ctrl+S).");
    }

    // usado pelo Unity em modo batch: abre a cena, aplica e guarda
    public static void RunFromBatch()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Apply(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("OwnedCardsSetup: cena guardada.");
    }

    static bool Apply(Scene scene)
    {
        UIManager ui = Object.FindFirstObjectByType<UIManager>(FindObjectsInactive.Include);
        if (ui == null)
        {
            Debug.LogError("OwnedCardsSetup: não encontrei o UIManager na cena.");
            return false;
        }

        Sprite[] sprites = new Sprite[CardAssets.Length];
        for (int i = 0; i < CardAssets.Length; i++)
        {
            string path = CardFolder + CardAssets[i] + ".png";
            sprites[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprites[i] == null)
                Debug.LogError($"OwnedCardsSetup: não consegui carregar o sprite {path} (tem de estar importado como Sprite).");
        }

        Undo.RecordObject(ui, "Setup Owned Cards");
        ui.cardSprites = sprites;
        EditorUtility.SetDirty(ui);
        return true;
    }
}
