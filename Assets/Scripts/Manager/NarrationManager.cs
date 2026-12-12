using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;

public class NarrationManager : MonoBehaviour
{
  public sealed class SpeechRequest
  {
    public string Text;
    public bool Done;
    public AudioClip Clip;
  }

  public static NarrationManager Instance { get; private set; }

  [Header("UnityPiper (voz offline)")]
  public string espeakDataPath = "espeak-ng-data";
  public string modelPath = "";
  [Tooltip("Desmarca para jogar sem narração Piper (útil se o Piper fechar o jogo).")]
  public bool enablePiper = true;

  private Abuksigun.Piper.Piper piper;
  private Abuksigun.Piper.PiperVoice voice;
  private int sampleRate = 22050;
  private bool ready;
  private bool loadFailed;

  private readonly Queue<SpeechRequest> textQueue = new Queue<SpeechRequest>();
  private readonly Queue<SpeechRequest> clipQueue = new Queue<SpeechRequest>();
  private SpeechRequest synthesizing;
  private Task<float[]> synthTask;
  private SpeechRequest playing;

  void Awake()
  {
    if (Instance != null && Instance != this)
    {
      Destroy(this);
      return;
    }
    Instance = this;
  }

  async void Start()
  {
    if (!enablePiper)
    {
      loadFailed = true;
      Debug.Log("NarrationManager: Piper desligado (enablePiper). Sem narração do dinheiro.");
      return;
    }

    string root = Application.streamingAssetsPath;
    string espeak = Path.Combine(root, espeakDataPath);
    string model = string.IsNullOrEmpty(modelPath) ? FindModel(root) : Path.Combine(root, modelPath);

    if (string.IsNullOrEmpty(model))
    {
      loadFailed = true;
      Debug.LogError("NarrationManager: não encontrei nenhum ficheiro .onnx em StreamingAssets. Põe a voz (o .onnx e o .onnx.json) em StreamingAssets. A narração do dinheiro fica desligada.");
      return;
    }

    try
    {
      if (!File.Exists(model))
        throw new FileNotFoundException("Modelo Piper não encontrado", model);

      Debug.Log($"NarrationManager: a carregar espeak de {espeak}");
      piper = await Abuksigun.Piper.Piper.LoadPiper(espeak);
      Debug.Log($"NarrationManager: espeak carregado. A carregar voz {model}");
      voice = await Abuksigun.Piper.PiperVoice.LoadPiperVoice(piper, model);
      Debug.Log("NarrationManager: voz carregada.");
      sampleRate = ReadSampleRate(model + ".json");
      ready = true;
      Debug.Log($"NarrationManager: voz Piper pronta ({Path.GetFileName(model)}).");
    }
    catch (Exception e)
    {
      loadFailed = true;
      Debug.LogError($"NarrationManager: não consegui carregar a voz Piper: {e.Message}");
    }
  }

  void Update()
  {
    if (loadFailed)
    {
      FlushAll();
      return;
    }

    if (!ready)
      return;

    if (synthesizing == null && textQueue.Count > 0)
    {
      synthesizing = textQueue.Dequeue();
      string text = synthesizing.Text;
      synthTask = Task.Run(() => voice.TextToPCMAudio(text));
    }

    if (synthesizing != null && synthTask.IsCompleted)
    {
      SpeechRequest request = synthesizing;
      synthesizing = null;

      if (synthTask.IsFaulted)
      {
        Debug.LogError($"NarrationManager: erro ao gerar a voz: {synthTask.Exception?.GetBaseException().Message}");
        request.Done = true;
      }
      else if (synthTask.Result.Length == 0)
      {
        request.Done = true;
      }
      else
      {
        request.Clip = MakeClip(synthTask.Result);
        clipQueue.Enqueue(request);
      }

      synthTask = null;
    }

    AudioSource source = SoundManager.Instance != null ? SoundManager.Instance.narratorSource : null;
    if (source == null)
      return;

    if (playing != null && (source.clip != playing.Clip || !source.isPlaying))
    {
      Finish(playing);
      playing = null;
    }

    if (playing == null && clipQueue.Count > 0 && !source.isPlaying)
    {
      playing = clipQueue.Dequeue();
      source.clip = playing.Clip;
      source.loop = false;
      source.Play();
    }
  }

  void OnDestroy()
  {
    if (Instance == this)
      Instance = null;

    voice?.Dispose();
    piper?.Dispose();
  }

  public static SpeechRequest Say(string text, bool replacePending = false)
  {
    var request = new SpeechRequest { Text = text };

    if (Instance == null)
    {
      Debug.LogWarning($"NarrationManager: sem instância na cena. Texto não falado: {text}");
      request.Done = true;
      return request;
    }

    return Instance.Enqueue(request, replacePending);
  }

  // espera pela fala, mas nunca mais do que maxSeconds: a narração não pode bloquear o jogo
  public static IEnumerator SayAndWait(string text, float maxSeconds = 12f)
  {
    SpeechRequest request = Say(text);
    float deadline = Time.realtimeSinceStartup + maxSeconds;
    while (!request.Done && Time.realtimeSinceStartup < deadline)
      yield return null;
  }

  static string FindModel(string root)
  {
    if (!Directory.Exists(root)) return null;
    string[] found = Directory.GetFiles(root, "*.onnx", SearchOption.AllDirectories);
    return found.Length > 0 ? found[0] : null;
  }

  SpeechRequest Enqueue(SpeechRequest request, bool replacePending)
  {
    if (loadFailed)
    {
      request.Done = true;
      return request;
    }

    if (replacePending)
    {
      Cancel(textQueue);
      Cancel(clipQueue);
    }

    textQueue.Enqueue(request);
    return request;
  }

  void FlushAll()
  {
    Cancel(textQueue);
    Cancel(clipQueue);

    if (synthesizing != null)
    {
      synthesizing.Done = true;
      synthesizing = null;
      synthTask = null;
    }

    if (playing != null)
    {
      Finish(playing);
      playing = null;
    }
  }

  static void Cancel(Queue<SpeechRequest> queue)
  {
    while (queue.Count > 0)
      Finish(queue.Dequeue());
  }

  static void Finish(SpeechRequest request)
  {
    request.Done = true;
    if (request.Clip != null)
    {
      Destroy(request.Clip);
      request.Clip = null;
    }
  }

  AudioClip MakeClip(float[] samples)
  {
    AudioClip clip = AudioClip.Create("Speech", samples.Length, 1, sampleRate, false);
    clip.SetData(samples, 0);
    return clip;
  }

  static int ReadSampleRate(string jsonPath)
  {
    Match match = Regex.Match(File.ReadAllText(jsonPath), "\"sample_rate\"\\s*:\\s*(\\d+)");
    return match.Success ? int.Parse(match.Groups[1].Value) : 22050;
  }
}