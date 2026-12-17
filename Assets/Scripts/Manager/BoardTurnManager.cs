using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using TMPro;

public class BoardTurnManager : MonoBehaviour
{
    private enum TileKind { Start, Property, Island, Prison, Tax, FreeParking, GoToPrison }

    [Header("Players")]
    public PlayerController p1;
    public PlayerController p2;

    [Header("Player Colors")]
    public Color p1Color = Color.red;
    public Color p2Color = Color.blue;

    [Header("Posição do peão na casa")]
    // 0 = centro do tile, 1 = borda exterior. ~0.85 = centro da faixa pequena (cinzenta) do lado de fora do tile
    public float edgeFraction = 0.85f;
    public float lateralFraction = 0.3f;

    [Header("Movimento (salto)")]
    public float hopDuration = 0.25f;
    public float hopHeight = 0.4f;

    [Header("Dados")]
    public float diceRestTime = 2f;
    public float diceMaxRollTime = 8f;
    public Transform diceSurface;

    [Header("Cameras")]
    public Camera mainCamera;

    [Header("References")]
    public UIManager ui;
    public Transform boardRoot;
    public Transform houseTemplate;
    public Transform diceTemplate;

    [Header("Casas")]
    public Vector3 houseReferenceEuler = new Vector3(-90f, 0f, -90f);
    public float houseFacingOffset = 180f;   // graus extra nas casas do lado de cima (10 a 24) para ficarem viradas para a faixa pequena
    public int houseReferenceTile = 4;

    [Header("Narração do número da casa (índice 0 = casa 1, até casa 32)")]
    public AudioClip[] tileNumberClips;

    [Header("Painel de compra (criado por Jobs > Build House Purchase UI)")]
    public HousePurchaseView purchaseView;

    [Header("Game Settings")]
    public int startingMoney = 1000000;
    public int lapBonus = 300000;
    public float taxPercent = 10f;
    public int maxUpgradesPerVisit = 2;   // quantas melhorias se podem comprar de cada vez (cada visita à casa)

    private static readonly string[] UpgradeNames = { "HouseAutism", "HouseBlind", "HouseDef", "HouseMobility" };
    private static readonly string[] UpgradeLabels = { "Intelectual", "Invisual", "Auditiva", "Mobilidade" };
    private static readonly Key[] UpgradeKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };
    private static readonly Key[] UpgradeNumpadKeys = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4 };
    private const string BaseName = "HouseBase";
    private const int PrisonIndex = 8;

    private const int DiceCount = 2;
    private const float SpawnHeightInDice = 3f;
    private const float ThrowSpeedInDice = 2f;
    private const float RestLinearInDice = 0.05f;
    private const float RestAngularSpeed = 0.2f;

    private static readonly int[] BuyPrices =
    {
        2000, 2000, 4000, 6000, 6000, 8000, 10000, 10000, 12000, 14000, 16000,
        18000, 20000, 22000, 22000, 24000, 26000, 28000, 35000, 50000, 50000, 50000
    };

    private static readonly int[][] RentByLevel =
    {
        new[] { 25000, 50000, 75000, 75000, 150000 },
        new[] { 28000, 55000, 83000, 83000, 165000 },
        new[] { 30000, 60000, 90000, 90000, 180000 },
        new[] { 33000, 65000, 98000, 98000, 195000 },
        new[] { 35000, 75000, 105000, 105000, 210000 },
        new[] { 38000, 75000, 113000, 113000, 225000 },
        new[] { 70000, 140000, 210000, 210000, 385000 },
        new[] { 75000, 150000, 225000, 225000, 413000 },
        new[] { 80000, 160000, 240000, 240000, 440000 },
        new[] { 85000, 170000, 255000, 255000, 468000 },
        new[] { 90000, 180000, 270000, 270000, 495000 },
        new[] { 113000, 225000, 338000, 338000, 615000 },
        new[] { 120000, 240000, 360000, 360000, 660000 },
        new[] { 128000, 255000, 383000, 383000, 701000 },
        new[] { 135000, 270000, 405000, 405000, 743000 },
        new[] { 143000, 285000, 428000, 428000, 784000 },
        new[] { 170000, 340000, 510000, 510000, 935000 },
        new[] { 180000, 360000, 540000, 540000, 990000 },
        new[] { 190000, 380000, 570000, 570000, 1045000 },
        new[] { 200000, 400000, 600000, 600000, 1100000 },
        new[] { 200000, 400000, 600000, 600000, 1100000 },
        new[] { 200000, 400000, 600000, 600000, 1100000 }
    };

    private static readonly int[][] UpgradeCosts =
    {
        new[] { 60000, 110000, 160000, 210000, 360000 },
        new[] { 60000, 110000, 160000, 210000, 360000 },
        new[] { 60000, 110000, 160000, 210000, 360000 },
        new[] { 100000, 150000, 200000, 250000, 400000 },
        new[] { 100000, 150000, 200000, 250000, 400000 },
        new[] { 120000, 170000, 220000, 270000, 420000 },
        new[] { 140000, 240000, 340000, 440000, 690000 },
        new[] { 140000, 240000, 340000, 440000, 690000 },
        new[] { 160000, 260000, 360000, 460000, 710000 },
        new[] { 180000, 280000, 380000, 480000, 730000 },
        new[] { 200000, 300000, 400000, 500000, 750000 },
        new[] { 220000, 370000, 520000, 670000, 1045000 },
        new[] { 240000, 390000, 540000, 690000, 1065000 },
        new[] { 260000, 410000, 560000, 710000, 1085000 },
        new[] { 260000, 410000, 560000, 710000, 1085000 },
        new[] { 280000, 430000, 580000, 730000, 1105000 },
        new[] { 300000, 500000, 700000, 900000, 1400000 },
        new[] { 320000, 520000, 720000, 920000, 1420000 },
        new[] { 350000, 550000, 750000, 950000, 1450000 },
        new[] { 400000, 600000, 800000, 1000000, 1500000 },
        new[] { 400000, 600000, 800000, 1000000, 1500000 },
        new[] { 400000, 600000, 800000, 1000000, 1500000 }
    };

    private Transform[] tiles;
    private int[] owners;
    private readonly List<int> purchaseOrder = new List<int>();   // casas pela ordem em que foram compradas
    private int[] houseLevels;
    private bool isP1Turn = true;
    private bool isWaitingInput = false;
    private bool isProcessingTurn = false;
    private bool isAnnouncingPosition = false;
    private bool isAnnouncingProperties = false;
    private bool isMoving = false;        // true enquanto o peão está a saltar as casas
    private bool skipMovement = false;    // pedido de skip (espaço durante o salto)

    private readonly Dictionary<int, int> propertyIndexByTile = new Dictionary<int, int>();
    private int[] propertyTileIndices;
    private readonly Dictionary<int, GameObject> spawnedHouses = new Dictionary<int, GameObject>();
    private readonly Dictionary<int, bool[]> houseUpgrades = new Dictionary<int, bool[]>();

    // estado da casa no início da visita: o que já estava comprado não se tira nem se paga outra vez
    private bool[] ownedBeforeVisit = new bool[0];
    private int ownedCountBeforeVisit;

    private int houseRefTile;
    private Vector3 houseScale = Vector3.one;
    private Vector3 boardCenter;
    private Vector3 boardMin;
    private Vector3 boardMax;
    private bool templateReady = false;

    private Vector3[] tileCenters;
    private Vector3[] tileExtents;
    private float[] tileTops;
    private float p1FeetOffset;
    private float p2FeetOffset;

    private Rigidbody[] diceBodies;
    private Transform[][] diceFaces;
    private float diceSize = 0f;
    private float surfaceY;

    private HousePurchaseUI purchaseUI;

    private int MaxUpgrades => UpgradeNames.Length;                                              // total por casa
    private int MaxUpgradesPerVisit => System.Math.Min(maxUpgradesPerVisit, UpgradeNames.Length); // por visita

    void Awake()
    {
        if (boardRoot == null)
        {
            GameObject go = GameObject.Find("Board 1");
            if (go != null) boardRoot = go.transform;
        }

        if (boardRoot == null)
        {
            Debug.LogError("BoardTurnManager: não encontrei o tabuleiro 'Board 1'.");
            enabled = false;
            return;
        }

        tiles = boardRoot.Cast<Transform>()
            .Where(t => int.TryParse(t.name, out _))
            .OrderBy(t => int.Parse(t.name))
            .ToArray();

        owners = new int[tiles.Length];
        houseLevels = new int[tiles.Length];

        int propertyCount = 0;
        for (int i = 0; i < tiles.Length; i++)
        {
            if (KindOf(i + 1) == TileKind.Property)
                propertyIndexByTile[i] = propertyCount++;
        }

        if (propertyCount > BuyPrices.Length)
            Debug.LogError($"BoardTurnManager: há {propertyCount} propriedades mas a tabela só tem {BuyPrices.Length}.");

        propertyTileIndices = propertyIndexByTile.Keys.OrderBy(i => i).ToArray();


        Vector3 sum = Vector3.zero;
        foreach (Transform t in tiles) sum += t.position;
        boardCenter = sum / tiles.Length;

        CaptureHouseTemplate();
        ComputeBoardBounds();
        MeasureFeetOffsets();
        Debug.Log($"BoardTurnManager: topo da casa 1 = {tileTops[0]}, pés P1 = {p1FeetOffset}, pés P2 = {p2FeetOffset}.");
        SetupDice();
        BuildPurchaseUI();
    }

    void Start()
    {
        if (tiles == null) return;

        if (Keyboard.current == null)
            Debug.LogError("BoardTurnManager: o teclado do Input System não está ativo, o Espaço e o Esc não funcionam. Em Edit > Project Settings > Player > Other Settings > Active Input Handling escolhe 'Both'.");

        Cursor.visible = false;
        Cursor.lockState = CursorLockMode.Locked;

        p1.money = startingMoney;
        p2.money = startingMoney;
        ui.UpdateMoneyUI(p1.money, p2.money);

        if (ui.dicePanel != null)
            ui.dicePanel.SetActive(false);

        ui.buyButton.gameObject.SetActive(false);
        ui.declineButton.gameObject.SetActive(false);
        HidePurchase();
        RefreshOwnedCards();
        UpdatePlayerVisualPosition();
        SwitchCamera(false);
        StartCoroutine(AnnounceFirstTurn());
    }

    IEnumerator AnnounceFirstTurn()
    {
        // enquanto anuncia o primeiro turno, o espaço não lança os dados
        isWaitingInput = true;
        isProcessingTurn = true;

        bool finished = false;
        try
        {
            yield return new WaitForSeconds(0.5f);
            yield return AnnounceTurnThenThrow(SoundManager.Instance.narr_P1Turn);
            finished = true;
        }
        finally
        {
            // se algo falhar aqui, libertamos o jogo em vez de ficar bloqueado para sempre
            if (!finished)
                Debug.LogError("BoardTurnManager: erro ao anunciar o primeiro turno, o jogo foi libertado.");
            isProcessingTurn = false;
            isWaitingInput = false;
        }
    }

    // Diz sempre o turno (P1Turn / P2Turn) e depois "ThrowDice", só então o jogador pode lançar.
    IEnumerator AnnounceTurnThenThrow(AudioClip turnClip)
    {
        if (SoundManager.Instance.narr_ThrowDice == null)
            Debug.LogWarning("BoardTurnManager: falta o áudio 'ThrowDice' (narr_ThrowDice no SoundManager).");

        SoundManager.Instance.PlayNarrator(turnClip);
        yield return new WaitUntil(() => !SoundManager.Instance.narratorSource.isPlaying);

        SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_ThrowDice);
        yield return new WaitUntil(() => !SoundManager.Instance.narratorSource.isPlaying);
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        // espaço enquanto o peão salta = skip até à última casa
        if (kb.spaceKey.wasPressedThisFrame && isMoving)
            skipMovement = true;

        if (kb.spaceKey.wasPressedThisFrame && !isWaitingInput && !isProcessingTurn)
            StartTurn();

        if (kb.cKey.wasPressedThisFrame && !isAnnouncingPosition && !isProcessingTurn)
            StartCoroutine(AnnounceCurrentPosition());

        if (kb.vKey.wasPressedThisFrame && !isAnnouncingProperties && !isProcessingTurn)
            StartCoroutine(AnnounceOwnedProperties());

        if (kb.mKey.wasPressedThisFrame)
            NarrationManager.Say(MoneyAnnouncement(), true);

    }

    string MoneyAnnouncement() => $"Jogador 1 tem {MoneySpeech.Euros(p1.money)}. Jogador 2 tem {MoneySpeech.Euros(p2.money)}.";

    int PlayerNumber(PlayerController p) => p == p1 ? 1 : 2;

    static TileKind KindOf(int number)
    {
        switch (number)
        {
            case 1: return TileKind.Start;
            case 5:
            case 13:
            case 21:
            case 29: return TileKind.Island;
            case 9: return TileKind.Prison;
            case 11:
            case 31: return TileKind.Tax;
            case 17: return TileKind.FreeParking;
            case 25: return TileKind.GoToPrison;
            default: return TileKind.Property;
        }
    }

    int PropertyIndex(int tileIdx) => propertyIndexByTile[tileIdx];

    int BuyPrice(int tileIdx) => BuyPrices[PropertyIndex(tileIdx)];

    int RentAtLevel(int tileIdx, int level)
    {
        int[] rents = RentByLevel[PropertyIndex(tileIdx)];
        return rents[System.Math.Min(level, rents.Length - 1)];
    }

    int RentFor(int tileIdx) => RentAtLevel(tileIdx, houseLevels[tileIdx]);

    int UpgradeTotal(int tileIdx, int count)
    {
        int[] costs = UpgradeCosts[PropertyIndex(tileIdx)];
        int sum = 0;
        for (int k = 0; k < count && k < costs.Length; k++)
            sum += costs[k];
        return sum;
    }

    IEnumerator AnnounceCurrentPosition()
    {
        isAnnouncingPosition = true;
        PlayerController activePlayer = isP1Turn ? p1 : p2;

        if (propertyIndexByTile.TryGetValue(activePlayer.currentPosition, out int propIdx))
        {
            SoundManager.Instance.PlayPropertyNarrator(propIdx);
            yield return new WaitUntil(() => !SoundManager.Instance.narratorSource.isPlaying);
        }

        isAnnouncingPosition = false;
    }

    IEnumerator AnnounceOwnedProperties()
    {
        isAnnouncingProperties = true;
        int playerNum = isP1Turn ? 1 : 2;

        List<int> owned = propertyIndexByTile.Keys
            .Where(i => owners[i] == playerNum)
            .OrderBy(i => i)
            .ToList();

        foreach (int tileIdx in owned)
        {
            SoundManager.Instance.PlayHaveHouseNarrator(propertyIndexByTile[tileIdx]);
            yield return new WaitUntil(() => !SoundManager.Instance.narratorSource.isPlaying);
        }

        isAnnouncingProperties = false;
    }

    void SayTileNumber(int tileIdx)
    {
        if (tileNumberClips == null || tileIdx < 0 || tileIdx >= tileNumberClips.Length || tileNumberClips[tileIdx] == null)
        {
            Debug.LogWarning($"BoardTurnManager: falta o áudio do número da casa {tileIdx + 1} (Tile Number Clips).");
            return;
        }

        SoundManager.Instance.PlayNarrator(tileNumberClips[tileIdx]);
    }

    void StartTurn()
    {
        if (diceBodies == null || diceBodies.Length != DiceCount)
        {
            Debug.LogError("BoardTurnManager: os dados não estão prontos, não é possível lançar.");
            return;
        }

        SoundManager.Instance.PlayDiceRoll();
        StartCoroutine(TurnFlow());
    }

    IEnumerator TurnFlow()
    {
        isWaitingInput = true;
        isProcessingTurn = true;

        // se o turno lançar uma exceção, as flags são repostas (senão o Espaço deixava de funcionar)
        // o fim de jogo não passa por aqui como erro, por isso continua bloqueado de propósito
        bool finished = false;
        try
        {
            yield return TurnFlowBody();
            finished = true;
        }
        finally
        {
            if (!finished)
            {
                Debug.LogError("BoardTurnManager: erro durante o turno, o jogo foi libertado.");
                isProcessingTurn = false;
                isWaitingInput = false;
            }
        }
    }

    IEnumerator TurnFlowBody()
    {
        int[] faces = null;
        yield return StartCoroutine(ThrowDice(result => faces = result));
        SoundManager.Instance.sfxSource.Stop();

        int steps = faces[0] + faces[1];

        PlayerController activePlayer = isP1Turn ? p1 : p2;
        int posBefore = activePlayer.currentPosition;
        Debug.Log($"BoardTurnManager: {(isP1Turn ? "P1" : "P2")} tirou {faces[0]} + {faces[1]} = {steps}, da casa {posBefore + 1} para a casa {(posBefore + steps) % tiles.Length + 1}.");

        foreach (int face in faces)
        {
            SoundManager.Instance.PlayDiceNarrator(face);
            yield return new WaitUntil(() => !SoundManager.Instance.narratorSource.isPlaying);
        }

        yield return StartCoroutine(MoveForward(activePlayer, steps));

        SoundManager.Instance.sfxSource.Stop();

        yield return StartCoroutine(AnnounceCurrentPosition());

        yield return StartCoroutine(ResolveTile());

        ui.UpdateMoneyUI(p1.money, p2.money);

        if (CheckGameOver())
            yield break;

        SwitchCamera(false);
        isP1Turn = !isP1Turn;

        AudioClip turnClip = isP1Turn ? SoundManager.Instance.narr_P1Turn : SoundManager.Instance.narr_P2Turn;
        yield return AnnounceTurnThenThrow(turnClip);

        isProcessingTurn = false;
        isWaitingInput = false;
    }

    IEnumerator MoveForward(PlayerController player, int steps)
    {
        int before = player.currentPosition;

        SwitchCamera(true);
        yield return StartCoroutine(MovePlayer(player, steps));

        if (player.currentPosition < before)
        {
            player.AddMoney(lapBonus);
            yield return StartCoroutine(NarrationManager.SayAndWait($"Jogador {PlayerNumber(player)} passa a partida e recebe {MoneySpeech.Euros(lapBonus)}. Fica com {MoneySpeech.Euros(player.money)}."));
        }

        ui.UpdateMoneyUI(p1.money, p2.money);
    }

    IEnumerator MovePlayer(PlayerController player, int steps)
    {
        Transform playerT = player.gameObject.transform;
        int target = (player.currentPosition + steps) % tiles.Length;

        isMoving = true;
        skipMovement = false;

        for (int i = 0; i < steps && !skipMovement; i++)
        {
            // espera que o número do passo anterior acabe antes de dizer o próximo (ou que o jogador faça skip)
            yield return new WaitUntil(() => skipMovement || !SoundManager.Instance.narratorSource.isPlaying);
            if (skipMovement) break;

            player.currentPosition = (player.currentPosition + 1) % tiles.Length;
            SayTileNumber(player.currentPosition);

            Vector3 start = playerT.position;
            Vector3 end = StandingPosition(player.currentPosition, player);

            SoundManager.Instance.PlayWalk();

            float elapsed = 0f;
            while (elapsed < hopDuration && !skipMovement)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / hopDuration);
                Vector3 pos = Vector3.Lerp(start, end, k);
                pos += Vector3.up * (Mathf.Sin(k * Mathf.PI) * hopHeight);
                playerT.position = pos;
                yield return null;
            }

            playerT.position = end;
        }

        if (skipMovement && player.currentPosition != target)
            yield return FinishMoveNow(player, target);

        skipMovement = false;
        isMoving = false;
    }

    // Skip: cala os passos e a narração das casas intermédias e põe o peão na casa final.
    // A casa final é anunciada só uma vez: casa com propriedade fica para o AnnounceCurrentPosition
    // (que diz a propriedade e já inclui o nome da casa); as outras casas dizem o número aqui.
    IEnumerator FinishMoveNow(PlayerController player, int target)
    {
        SoundManager.Instance.sfxSource.Stop();
        SoundManager.Instance.narratorSource.Stop();

        player.currentPosition = target;
        PlaceOnTile(player);

        if (!propertyIndexByTile.ContainsKey(target))
        {
            SayTileNumber(target);
            yield return new WaitUntil(() => !SoundManager.Instance.narratorSource.isPlaying);
        }
    }

    IEnumerator ResolveTile()
    {
        PlayerController current = isP1Turn ? p1 : p2;
        PlayerController opponent = isP1Turn ? p2 : p1;
        int tileIdx = current.currentPosition;

        switch (KindOf(tileIdx + 1))
        {
            case TileKind.Property:
                yield return HandleProperty(current, opponent, tileIdx);
                break;

            case TileKind.Tax:
                {
                    int tax = (int)(PropertyWorth(isP1Turn ? 1 : 2) * taxPercent / 100f);
                    Debug.Log($"BoardTurnManager: imposto de {tax} ({taxPercent}% das propriedades).");
                    current.SubtractMoney(tax);
                    yield return StartCoroutine(NarrationManager.SayAndWait($"Jogador {PlayerNumber(current)} paga imposto de {MoneySpeech.Euros(tax)}. Fica com {MoneySpeech.Euros(current.money)}."));
                    break;
                }

            case TileKind.FreeParking:
                {
                    int target = tileIdx;
                    yield return StartCoroutine(ChooseDestination(t => target = t));
                    int steps = (target - tileIdx + tiles.Length) % tiles.Length;
                    yield return StartCoroutine(MoveForward(current, steps));
                    yield return StartCoroutine(AnnounceCurrentPosition());
                    yield return StartCoroutine(ResolveTile());
                    break;
                }

            case TileKind.GoToPrison:
                current.currentPosition = PrisonIndex;
                PlaceOnTile(current);
                SayTileNumber(PrisonIndex);
                yield return new WaitUntil(() => !SoundManager.Instance.narratorSource.isPlaying);
                break;
        }

        ui.housePanel.SetActive(false);
        HidePurchase();
        ui.UpdateMoneyUI(p1.money, p2.money);
    }

    IEnumerator HandleProperty(PlayerController current, PlayerController opponent, int tileIdx)
    {
        int myNum = isP1Turn ? 1 : 2;
        int owner = owners[tileIdx];

        if (owner == 0)
            yield return HandleBuy(current, tileIdx, myNum);
        else if (owner == myNum)
            yield return HandleOwnUpgrades(current, tileIdx);
        else if (owner != myNum)
            yield return HandleRent(current, opponent, owner, tileIdx);
    }

    IEnumerator ChooseDestination(System.Action<int> onDone)
    {
        int choice = 0;
        bool decided = false;

        ShowPurchaseScreen();
        ShowDestinationChoice(choice);
        SayTileNumber(propertyTileIndices[choice]);

        yield return null;

        while (!decided)
        {
            int click = purchaseUI.TakeClick();
            Keyboard kb = Keyboard.current;
            bool changed = false;

            if (click == HousePurchaseUI.ClickBuy)
            {
                decided = true;
            }
            else if (click == HousePurchaseUI.ClickPrev || (kb != null && kb.leftArrowKey.wasPressedThisFrame))
            {
                choice = (choice - 1 + propertyTileIndices.Length) % propertyTileIndices.Length;
                changed = true;
            }
            else if (click == HousePurchaseUI.ClickNext || (kb != null && kb.rightArrowKey.wasPressedThisFrame))
            {
                choice = (choice + 1) % propertyTileIndices.Length;
                changed = true;
            }
            else if (ConfirmPressed())
            {
                decided = true;
            }

            if (changed)
            {
                ShowDestinationChoice(choice);
                SayTileNumber(propertyTileIndices[choice]);
            }

            yield return null;
        }

        onDone(propertyTileIndices[choice]);
    }

    void ShowDestinationChoice(int choice)
    {
        int t = propertyTileIndices[choice];
        purchaseUI.ShowDestination(
            "Carro: escolhe a casa",
            $"Casa {t + 1}   Preco de compra: {Money(BuyPrice(t))}        Renda: {Money(RentFor(t))}");
    }

    IEnumerator HandleRent(PlayerController payer, PlayerController receiver, int ownerNum, int tileIdx)
    {
        int rent = RentFor(tileIdx);

        ShowTextScreen();
        ui.houseText.text = $"Owner: Player {ownerNum}\nRent: {Money(rent)}\n\nEnter: pay";
        NarrationManager.Say($"Casa {tileIdx + 1} é do Jogador {ownerNum}. Renda de {MoneySpeech.Euros(rent)}. Carrega em Enter para pagar.");

        yield return new WaitUntil(ConfirmPressed);

        payer.SubtractMoney(rent);
        receiver.AddMoney(rent);

        yield return StartCoroutine(NarrationManager.SayAndWait($"Jogador {PlayerNumber(payer)} paga {MoneySpeech.Euros(rent)} ao Jogador {ownerNum}. Fica com {MoneySpeech.Euros(payer.money)}."));
    }

    IEnumerator HandleBuy(PlayerController buyer, int tileIdx, int buyerNum)
    {
        int price = BuyPrice(tileIdx);
        bool buyFocused = true;

        ShowPurchaseScreen();
        ShowBuyChoice(tileIdx, buyFocused);

        SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_BuyHouse);
        yield return new WaitUntil(() => !SoundManager.Instance.narratorSource.isPlaying);

        NarrationManager.Say($"Casa {tileIdx + 1}. Preço {MoneySpeech.Euros(price)}. Renda {MoneySpeech.Euros(RentAtLevel(tileIdx, 0))}.");

        bool decided = false;
        bool bought = false;

        while (!decided)
        {
            int click = purchaseUI.TakeClick();
            Keyboard kb = Keyboard.current;

            if (click == HousePurchaseUI.ClickBuy)
            {
                bought = true;
                decided = true;
            }
            else if (click == HousePurchaseUI.ClickDecline)
            {
                bought = false;
                decided = true;
            }
            else if (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame))
            {
                buyFocused = !buyFocused;
                ShowBuyChoice(tileIdx, buyFocused);
                SoundManager.Instance.PlayNarrator(buyFocused ? SoundManager.Instance.narr_Yes : SoundManager.Instance.narr_No);
            }
            else if (ConfirmPressed())
            {
                bought = buyFocused;
                decided = true;
            }

            yield return null;
        }

        if (bought && buyer.money >= price)
        {
            SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_Yes);
            yield return new WaitUntil(() => !SoundManager.Instance.narratorSource.isPlaying);

            owners[tileIdx] = buyerNum;
            purchaseOrder.Add(tileIdx);
            houseLevels[tileIdx] = 0;
            RefreshOwnedCards();
            buyer.SubtractMoney(price);
            ui.UpdateMoneyUI(p1.money, p2.money);

            yield return StartCoroutine(NarrationManager.SayAndWait($"Jogador {buyerNum} compra a casa {tileIdx + 1} por {MoneySpeech.Euros(price)}. Fica com {MoneySpeech.Euros(buyer.money)}."));

            GameObject house = SpawnHouse(tileIdx);
            yield return ChooseUpgrades(buyer, tileIdx, house);
        }
        else
        {
            SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_No);
            yield return new WaitUntil(() => !SoundManager.Instance.narratorSource.isPlaying);
        }
    }

    // Casa própria: volta a cair nela e pode comprar mais melhorias (2 por visita, 4 no total)
    IEnumerator HandleOwnUpgrades(PlayerController owner, int tileIdx)
    {
        if (!spawnedHouses.TryGetValue(tileIdx, out GameObject house) || house == null)
            yield break;

        if (houseLevels[tileIdx] >= MaxUpgrades)
        {
            SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_No);
            yield break;
        }

        yield return ChooseUpgrades(owner, tileIdx, house);
    }

    IEnumerator ChooseUpgrades(PlayerController buyer, int tileIdx, GameObject house)
    {
        // o que a casa já tem (visitas anteriores) continua marcado; a contagem começa do que já existe
        bool[] chosen = houseUpgrades.TryGetValue(tileIdx, out bool[] previous) ? (bool[])previous.Clone() : new bool[UpgradeNames.Length];
        int count = houseLevels[tileIdx];
        ownedBeforeVisit = (bool[])chosen.Clone();
        ownedCountBeforeVisit = count;
        int confirmRow = UpgradeNames.Length;   // a última linha é "Confirmar"
        int focus = 0;

        ShowPurchaseScreen();
        ShowUpgradeChoice(tileIdx, chosen, count, focus);
        SoundManager.Instance.PlayUpgradeNarrator(focus);
        AnnounceUpgradeFocus(tileIdx, chosen, count, focus);

        yield return null;

        bool confirmed = false;
        while (!confirmed)
        {
            bool dirty = false;
            int click = purchaseUI.TakeClick();
            Keyboard kb = Keyboard.current;

            if (click == HousePurchaseUI.ClickBuy)
            {
                confirmed = true;
            }
            else if (click >= HousePurchaseUI.ClickUpgradeBase)
            {
                focus = click - HousePurchaseUI.ClickUpgradeBase;
                ToggleUpgrade(focus, buyer, tileIdx, house, chosen, ref count);
                dirty = true;
            }
            else if (kb != null && (kb.downArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame))
            {
                focus = (focus + 1) % (confirmRow + 1);
                dirty = true;
                PlayUpgradeFocusSound(focus, confirmRow);
                AnnounceUpgradeFocus(tileIdx, chosen, count, focus);
            }
            else if (kb != null && (kb.upArrowKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame))
            {
                focus = (focus - 1 + confirmRow + 1) % (confirmRow + 1);
                dirty = true;
                PlayUpgradeFocusSound(focus, confirmRow);
                AnnounceUpgradeFocus(tileIdx, chosen, count, focus);
            }
            else if (ConfirmPressed())
            {
                if (focus == confirmRow)
                {
                    confirmed = true;
                }
                else
                {
                    ToggleUpgrade(focus, buyer, tileIdx, house, chosen, ref count);
                    dirty = true;
                }
            }
            else if (kb != null)
            {
                for (int i = 0; i < UpgradeNames.Length; i++)
                {
                    if (kb[UpgradeKeys[i]].wasPressedThisFrame || kb[UpgradeNumpadKeys[i]].wasPressedThisFrame)
                    {
                        focus = i;
                        ToggleUpgrade(i, buyer, tileIdx, house, chosen, ref count);
                        dirty = true;
                        break;
                    }
                }
            }

            if (dirty && !confirmed)
                ShowUpgradeChoice(tileIdx, chosen, count, focus);

            yield return null;
        }

        // paga só o que foi comprado nesta visita
        int spent = UpgradeTotal(tileIdx, count) - UpgradeTotal(tileIdx, ownedCountBeforeVisit);
        buyer.SubtractMoney(spent);
        houseLevels[tileIdx] = count;
        houseUpgrades[tileIdx] = chosen;
        HidePurchase();
        ui.UpdateMoneyUI(p1.money, p2.money);

        if (spent > 0)
            yield return StartCoroutine(NarrationManager.SayAndWait($"Jogador {PlayerNumber(buyer)} compra melhorias por {MoneySpeech.Euros(spent)}. Fica com {MoneySpeech.Euros(buyer.money)}."));
    }

    // Ao focar uma melhoria diz o nome; ao focar "Confirmar" toca o "Sim".
    void PlayUpgradeFocusSound(int focus, int confirmRow)
    {
        if (focus < confirmRow)
            SoundManager.Instance.PlayUpgradeNarrator(focus);
        else
            SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_Yes);
    }

    void AnnounceUpgradeFocus(int tileIdx, bool[] chosen, int count, int focus)
    {
        string text;
        if (focus == UpgradeNames.Length)
            text = $"Confirmar. Total {MoneySpeech.Euros(UpgradeTotal(tileIdx, count) - UpgradeTotal(tileIdx, ownedCountBeforeVisit))}.";
        else if (ownedBeforeVisit[focus])
            text = "Já comprada.";
        else if (chosen[focus])
            text = "Selecionada.";
        else if (count >= MaxUpgrades)
            text = "Todas as melhorias compradas.";
        else if (count - ownedCountBeforeVisit >= MaxUpgradesPerVisit)
            text = "Limite de duas melhorias por visita.";
        else
            text = $"Custa {MoneySpeech.Euros(UpgradeTotal(tileIdx, count + 1) - UpgradeTotal(tileIdx, count))}.";

        NarrationManager.Say(text, true);
    }

    void ToggleUpgrade(int i, PlayerController buyer, int tileIdx, GameObject house, bool[] chosen, ref int count)
    {
        if (chosen[i] && ownedBeforeVisit[i])
        {
            // melhoria já comprada em visitas anteriores: não se tira
            SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_No);
        }
        else if (chosen[i])
        {
            chosen[i] = false;
            count--;
            SetChildActive(house, UpgradeNames[i], false);
            SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_No);
        }
        else if (count < MaxUpgrades && count - ownedCountBeforeVisit < MaxUpgradesPerVisit
                 && buyer.money >= UpgradeTotal(tileIdx, count + 1) - UpgradeTotal(tileIdx, ownedCountBeforeVisit))
        {
            chosen[i] = true;
            count++;
            SetChildActive(house, UpgradeNames[i], true);
            SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_Yes);
        }
        else
        {
            SoundManager.Instance.PlayNarrator(SoundManager.Instance.narr_No);
        }
    }

    bool CheckGameOver()
    {
        if (p1.money < 0)
        {
            TriggerGameOver("Player 2");
            return true;
        }
        if (p2.money < 0)
        {
            TriggerGameOver("Player 1");
            return true;
        }
        return false;
    }

    void TriggerGameOver(string winnerName)
    {
        SwitchCamera(false);
        isProcessingTurn = true;
        isWaitingInput = true;
        ui.ShowGameOver(winnerName);
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }

    int PropertyWorth(int playerNum)
    {
        int total = 0;
        foreach (int tileIdx in propertyIndexByTile.Keys)
        {
            if (owners[tileIdx] != playerNum) continue;
            total += BuyPrice(tileIdx) + UpgradeTotal(tileIdx, houseLevels[tileIdx]);
        }
        return total;
    }

    // sem símbolo de euro nem acentos: a fonte do jogo não os desenha bem
    static string Money(int value) => value.ToString("N0", CultureInfo.InvariantCulture) + " EUR";

    void ShowPurchaseScreen()
    {
        ui.housePanel.SetActive(true);
        ui.houseText.gameObject.SetActive(false);
        purchaseUI.Show(true);
    }

    void ShowTextScreen()
    {
        ui.housePanel.SetActive(true);
        HidePurchase();
        ui.houseText.gameObject.SetActive(true);
    }

    void HidePurchase()
    {
        if (purchaseUI != null) purchaseUI.Show(false);
    }

    void ShowBuyChoice(int tileIdx, bool buyFocused)
    {
        purchaseUI.ShowBuy(
            $"Casa {tileIdx + 1} disponivel",
            $"Preco de compra: {Money(BuyPrice(tileIdx))}        Renda: {Money(RentAtLevel(tileIdx, 0))}",
            buyFocused);
    }

    void ShowUpgradeChoice(int tileIdx, bool[] chosen, int count, int focus)
    {
        purchaseUI.ShowUpgrades(
            $"Casa {tileIdx + 1}: melhorias ({count}/{MaxUpgrades})",
            $"Custo desta visita: {Money(UpgradeTotal(tileIdx, count) - UpgradeTotal(tileIdx, ownedCountBeforeVisit))}        Renda: {Money(RentAtLevel(tileIdx, count))}",
            chosen,
            focus);
    }



    // Grupos de cor das casas. A cor de cada grupo é a das cartas em Art/UI/Cards (mesma ordem de UIManager.cardSprites).
    static readonly string[] CardGroupNames = { "Azul", "Castanho", "Verde", "Azul claro", "Laranja", "Rosa", "Vermelho", "Amarelo" };

    // Grupo de cor de cada propriedade, pela ordem das casas: castanho x3, ciano x3, rosa x2, laranja x3, vermelho x3, amarelo x3, verde x3, azul escuro x2.
    // A cor visível da casa vem da textura do tabuleiro, por isso não se lê do material. Índices: ver CardGroupNames.
    static readonly int[] CardGroupByProperty = { 1, 1, 1, 3, 3, 3, 5, 5, 4, 4, 4, 6, 6, 6, 7, 7, 7, 2, 2, 2, 0, 0 };

    int CardGroupOf(int tileIdx)
    {
        return CardGroupByProperty[propertyIndexByTile[tileIdx]];
    }

    void RefreshOwnedCards()
    {
        if (ui == null) return;

        for (int playerNum = 1; playerNum <= 2; playerNum++)
        {
            // pela ordem de compra: a cor nova aparece à direita, as da mesma cor empilham-se
            List<int> groups = new List<int>();
            foreach (int tileIdx in purchaseOrder)
            {
                if (owners[tileIdx] == playerNum)
                    groups.Add(CardGroupOf(tileIdx));
            }

            ui.SetOwnedCards(playerNum, groups.ToArray());
        }
    }

    static bool ConfirmPressed()
    {
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
    }

    void BuildPurchaseUI()
    {
        if (purchaseView == null)
            purchaseView = FindFirstObjectByType<HousePurchaseView>(FindObjectsInactive.Include);

        if (purchaseView == null)
        {
            Debug.LogError("BoardTurnManager: não há painel de compra na cena. Corre Jobs > Build House Purchase UI.");
            return;
        }

        purchaseUI = new HousePurchaseUI(purchaseView, UpgradeLabels);
        purchaseUI.Show(false);
    }



    void SetupDice()
    {
        if (diceTemplate == null)
        {
            GameObject go = GameObject.Find("Dice");
            if (go != null) diceTemplate = go.transform;
        }

        if (diceTemplate == null)
        {
            Debug.LogError("BoardTurnManager: modelo do dado 'Dice' não encontrado.");
            return;
        }

        diceBodies = new Rigidbody[DiceCount];
        diceFaces = new Transform[DiceCount][];

        for (int i = 0; i < DiceCount; i++)
        {
            GameObject die = Instantiate(diceTemplate.gameObject);
            die.name = $"Dice_{i + 1}";
            die.SetActive(true);

            diceBodies[i] = PrepareDie(die.transform);
            diceFaces[i] = FindFaces(die.transform);
        }

        diceTemplate.gameObject.SetActive(false);

        surfaceY = FindSurfaceHeight();
        CreateDiceFloor();
    }

    float FindSurfaceHeight()
    {
        if (diceSurface == null)
        {
            diceSurface = boardRoot.Find("Middle");
            if (diceSurface == null) diceSurface = boardRoot.Find("Base");
        }

        if (diceSurface == null)
        {
            Debug.LogWarning("BoardTurnManager: não encontrei 'Middle' nem 'Base' no tabuleiro; os dados caem à altura do topo das casas.");
            return boardMax.y;
        }

        float y = diceSurface.position.y;
        Renderer[] renderers = diceSurface.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            y = float.NegativeInfinity;
            foreach (Renderer r in renderers)
                y = Mathf.Max(y, r.bounds.max.y);
        }

        Debug.Log($"BoardTurnManager: superfície dos dados em '{diceSurface.name}', altura {y}.");
        return y;
    }

    Rigidbody PrepareDie(Transform die)
    {
        LocalBounds(die, out Vector3 min, out Vector3 max);

        BoxCollider box = die.GetComponent<BoxCollider>();
        if (box == null) box = die.gameObject.AddComponent<BoxCollider>();
        box.center = (min + max) * 0.5f;
        box.size = max - min;

        Rigidbody rb = die.GetComponent<Rigidbody>();
        if (rb == null) rb = die.gameObject.AddComponent<Rigidbody>();
        rb.mass = 1f;
        rb.maxAngularVelocity = 50f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.isKinematic = true;

        Vector3 worldSize = Vector3.Scale(box.size, die.lossyScale);
        diceSize = Mathf.Max(diceSize, Mathf.Max(worldSize.x, Mathf.Max(worldSize.y, worldSize.z)));

        return rb;
    }

    static void LocalBounds(Transform root, out Vector3 min, out Vector3 max)
    {
        min = Vector3.positiveInfinity;
        max = Vector3.negativeInfinity;

        foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;

            Bounds mb = mf.sharedMesh.bounds;
            for (int c = 0; c < 8; c++)
            {
                Vector3 corner = new Vector3(
                    (c & 1) != 0 ? mb.max.x : mb.min.x,
                    (c & 2) != 0 ? mb.max.y : mb.min.y,
                    (c & 4) != 0 ? mb.max.z : mb.min.z);

                Vector3 p = root.InverseTransformPoint(mf.transform.TransformPoint(corner));
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
        }

        if (min.x > max.x)
        {
            Debug.LogError($"BoardTurnManager: o dado '{root.name}' não tem malhas.");
            min = max = Vector3.zero;
        }
    }

    static Transform[] FindFaces(Transform die)
    {
        Transform[] faces = new Transform[6];

        foreach (Transform t in die.GetComponentsInChildren<Transform>())
        {
            if (t == die) continue;

            for (int f = 0; f < faces.Length; f++)
            {
                if (faces[f] == null && t.name == (f + 1).ToString())
                    faces[f] = t;
            }
        }

        for (int f = 0; f < faces.Length; f++)
        {
            if (faces[f] == null)
                Debug.LogError($"BoardTurnManager: falta a face {f + 1} no dado '{die.name}'.");
        }

        return faces;
    }

    void ComputeBoardBounds()
    {
        boardMin = Vector3.positiveInfinity;
        boardMax = Vector3.negativeInfinity;

        tileCenters = new Vector3[tiles.Length];
        tileExtents = new Vector3[tiles.Length];
        tileTops = new float[tiles.Length];

        for (int i = 0; i < tiles.Length; i++)
        {
            Vector3 min = Vector3.positiveInfinity;
            Vector3 max = Vector3.negativeInfinity;

            Renderer[] renderers = tiles[i].GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                min = tiles[i].position;
                max = tiles[i].position;
            }

            foreach (Renderer r in renderers)
            {
                min = Vector3.Min(min, r.bounds.min);
                max = Vector3.Max(max, r.bounds.max);
            }

            tileCenters[i] = (min + max) * 0.5f;
            tileExtents[i] = (max - min) * 0.5f;
            tileTops[i] = max.y;

            boardMin = Vector3.Min(boardMin, min);
            boardMax = Vector3.Max(boardMax, max);
        }
    }

    void MeasureFeetOffsets()
    {
        p1FeetOffset = FeetOffset(p1);
        p2FeetOffset = FeetOffset(p2);
    }

    static float FeetOffset(PlayerController player)
    {
        if (player == null) return 0f;

        Transform t = player.gameObject.transform;
        Renderer[] renderers = t.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return 0f;

        float lowest = float.PositiveInfinity;
        foreach (Renderer r in renderers)
            lowest = Mathf.Min(lowest, r.bounds.min.y);

        return t.position.y - lowest;
    }

    void CreateDiceFloor()
    {
        float margin = diceSize * 2f;
        Vector3 center = (boardMin + boardMax) * 0.5f;
        Vector3 size = (boardMax - boardMin) + new Vector3(margin * 2f, 0f, margin * 2f);

        GameObject floor = new GameObject("DiceFloor");
        floor.transform.position = new Vector3(center.x, surfaceY - 0.5f, center.z);

        BoxCollider col = floor.AddComponent<BoxCollider>();
        col.size = new Vector3(size.x, 1f, size.z);
    }

    IEnumerator ThrowDice(System.Action<int[]> onDone)
    {
        for (int i = 0; i < DiceCount; i++)
            LaunchDie(i);

        float elapsed = 0f;
        float restingTime = 0f;
        bool timedOut = false;
        bool rollSoundStopped = false;

        while (true)
        {
            yield return null;
            elapsed += Time.deltaTime;

            bool allResting = true;
            for (int i = 0; i < DiceCount; i++)
            {
                Rigidbody rb = diceBodies[i];

                if (IsOutOfBoard(rb.position))
                {
                    Debug.Log($"BoardTurnManager: {rb.name} saiu do tabuleiro, é lançado de novo.");
                    LaunchDie(i);
                    allResting = false;
                }
                else if (!IsResting(rb))
                {
                    allResting = false;
                }
            }

            restingTime = allResting ? restingTime + Time.deltaTime : 0f;

            // o som de lançar acaba assim que os dados param, e não só no fim da confirmação de 2 s
            if (allResting && !rollSoundStopped)
            {
                SoundManager.Instance.StopDiceRoll();
                rollSoundStopped = true;
            }

            if (restingTime >= diceRestTime)
                break;

            if (elapsed >= diceMaxRollTime)
            {
                timedOut = true;
                break;
            }
        }

        if (timedOut)
            Debug.LogWarning("BoardTurnManager: os dados não pararam a tempo, conta as faces que estão para cima.");

        int[] faces = new int[DiceCount];
        for (int i = 0; i < DiceCount; i++)
            faces[i] = ReadTopFace(i);

        onDone(faces);
    }

    void LaunchDie(int i)
    {
        Rigidbody rb = diceBodies[i];

        Vector3 offset = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * diceSize;
        Vector3 spawn = new Vector3(boardCenter.x, surfaceY + diceSize * SpawnHeightInDice, boardCenter.z) + offset;

        rb.isKinematic = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.position = spawn;
        rb.rotation = Random.rotation;
        rb.transform.SetPositionAndRotation(rb.position, rb.rotation);
        Physics.SyncTransforms();
        rb.WakeUp();

        Vector3 horizontal = new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized;
        rb.linearVelocity = horizontal * (diceSize * ThrowSpeedInDice) + Vector3.up * diceSize;
        rb.angularVelocity = Random.insideUnitSphere * 20f;
    }

    bool IsResting(Rigidbody rb)
    {
        float linearLimit = diceSize * RestLinearInDice;
        return rb.linearVelocity.sqrMagnitude < linearLimit * linearLimit
            && rb.angularVelocity.sqrMagnitude < RestAngularSpeed * RestAngularSpeed;
    }

    bool IsOutOfBoard(Vector3 p)
    {
        float margin = diceSize * 2f;
        return p.x < boardMin.x - margin || p.x > boardMax.x + margin
            || p.z < boardMin.z - margin || p.z > boardMax.z + margin
            || p.y < surfaceY - margin;
    }

    int ReadTopFace(int dieIndex)
    {
        Transform[] faces = diceFaces[dieIndex];

        Vector3[] centers = new Vector3[faces.Length];
        Vector3 average = Vector3.zero;
        for (int f = 0; f < faces.Length; f++)
        {
            centers[f] = faces[f] != null ? FaceCenter(faces[f]) : diceBodies[dieIndex].position;
            average += centers[f];
        }
        average /= faces.Length;

        int top = 1;
        float best = float.NegativeInfinity;
        for (int f = 0; f < faces.Length; f++)
        {
            if (faces[f] == null) continue;

            float dot = Vector3.Dot((centers[f] - average).normalized, Vector3.up);
            if (dot > best)
            {
                best = dot;
                top = f + 1;
            }
        }

        return top;
    }

    static Vector3 FaceCenter(Transform face)
    {
        Renderer[] renderers = face.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return face.position;

        Vector3 sum = Vector3.zero;
        foreach (Renderer r in renderers) sum += r.bounds.center;
        return sum / renderers.Length;
    }

    void CaptureHouseTemplate()
    {
        if (houseTemplate == null)
        {
            GameObject go = GameObject.Find("House");
            if (go != null) houseTemplate = go.transform;
        }

        if (houseTemplate == null || tiles == null || tiles.Length == 0)
        {
            Debug.LogError("BoardTurnManager: casa de referência não encontrada.");
            return;
        }

        houseRefTile = FindNearestTile(houseTemplate.position);
        Debug.Log($"BoardTurnManager: casa de referência está na casa {houseRefTile + 1}.");

        houseScale = houseTemplate.lossyScale;
        templateReady = true;

        houseTemplate.gameObject.SetActive(false);
    }

    int FindNearestTile(Vector3 point)
    {
        int best = 0;
        float bestDist = float.MaxValue;
        for (int i = 0; i < tiles.Length; i++)
        {
            float d = (tiles[i].position - point).sqrMagnitude;
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return best;
    }

    GameObject SpawnHouse(int index)
    {
        if (!templateReady)
        {
            Debug.LogWarning("BoardTurnManager: modelo da casa não está pronto, casa não criada.");
            return null;
        }

        Vector3 e = houseReferenceEuler;
        Quaternion referenceRotation = Quaternion.Euler(e.x, e.y, e.z);
        int refIndex = System.Math.Clamp(houseReferenceTile - 1, 0, tileCenters.Length - 1);
        float yaw = Vector3.SignedAngle(SideDirection(refIndex), SideDirection(index), Vector3.up);
        // a frente da casa vira para a faixa pequena (lado de fora do tile).
        // No lado de cima do tabuleiro (casas 10 a 24: rosa, laranja, vermelho, amarelo) o modelo sai ao contrário e
        // precisa do houseFacingOffset; nos outros lados já fica certo.
        int tileNumber = index + 1;
        float facing = tileNumber >= 10 && tileNumber <= 24 ? houseFacingOffset : 0f;
        Quaternion rotation = Quaternion.AngleAxis(yaw + facing, Vector3.up) * referenceRotation;

        GameObject house = Instantiate(houseTemplate.gameObject);
        house.name = $"House_{index + 1}";

        Transform t = house.transform;
        t.SetParent(null, true);
        t.localScale = houseScale;
        t.rotation = rotation;
        house.SetActive(true);

        SetBaseOnly(house);
        CenterOnTile(t, index);

        ApplyColorToHouse(house, owners[index] == 1 ? p1Color : p2Color);

        spawnedHouses[index] = house;
        return house;
    }

    Vector3 SideDirection(int index)
    {
        Vector3 v = tileCenters[index] - boardCenter;
        if (Mathf.Abs(v.x) > Mathf.Abs(v.z))
            return new Vector3(v.x >= 0f ? 1f : -1f, 0f, 0f);
        return new Vector3(0f, 0f, v.z >= 0f ? 1f : -1f);
    }

    void CenterOnTile(Transform house, int index)
    {
        Bounds b = RendererBounds(house);
        Vector3 c = tileCenters[index];
        house.position += new Vector3(c.x - b.center.x, tileTops[index] - b.min.y, c.z - b.center.z);
    }

    static Bounds RendererBounds(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
            return new Bounds(root.position, Vector3.zero);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }

    static void SetBaseOnly(GameObject house)
    {
        SetChildActive(house, BaseName, true);
        foreach (string upgrade in UpgradeNames)
            SetChildActive(house, upgrade, false);
    }

    static void SetChildActive(GameObject house, string childName, bool active)
    {
        if (house == null) return;

        Transform child = house.transform.Find(childName);
        if (child != null)
            child.gameObject.SetActive(active);
        else
            Debug.LogWarning($"BoardTurnManager: a casa '{house.name}' não tem o filho '{childName}'.");
    }

    void ApplyColorToHouse(GameObject houseObj, Color color)
    {
        Renderer[] renderers = houseObj.GetComponentsInChildren<Renderer>();
        foreach (Renderer r in renderers)
            r.material.color = color;
    }

    void UpdatePlayerVisualPosition()
    {
        PlaceOnTile(p1);
        PlaceOnTile(p2);
    }

    void PlaceOnTile(PlayerController player)
    {
        if (player == null || tiles == null || tiles.Length == 0) return;

        player.gameObject.transform.position = StandingPosition(player.currentPosition, player);
    }

    Vector3 StandingPosition(int tileIdx, PlayerController player)
    {
        Vector3 center = tileCenters[tileIdx];
        Vector3 extents = tileExtents[tileIdx];

        Vector3 outward = new Vector3(center.x - boardCenter.x, 0f, center.z - boardCenter.z);
        outward = outward.sqrMagnitude > 0.0001f ? outward.normalized : Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, outward).normalized;

        float reachOut = Mathf.Abs(outward.x) * extents.x + Mathf.Abs(outward.z) * extents.z;
        float reachSide = Mathf.Abs(side.x) * extents.x + Mathf.Abs(side.z) * extents.z;
        float lateral = (player == p1 ? -1f : 1f) * lateralFraction * reachSide;

        Vector3 xz = new Vector3(center.x, 0f, center.z) + outward * (reachOut * edgeFraction) + side * lateral;
        float feet = player == p1 ? p1FeetOffset : p2FeetOffset;

        return new Vector3(xz.x, tileTops[tileIdx] + feet, xz.z);
    }

    void SwitchCamera(bool toPlayer)
    {
        if (mainCamera != null)
            mainCamera.gameObject.SetActive(!toPlayer);

        if (p1 != null && p1.playerCamera != null)
            p1.playerCamera.gameObject.SetActive(toPlayer && isP1Turn);

        if (p2 != null && p2.playerCamera != null)
            p2.playerCamera.gameObject.SetActive(toPlayer && !isP1Turn);
    }
}