using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class StyleManager : MonoBehaviour
{
    [Header("Referencias")]
    public StyleDatabase database;
    public Transform contentParent; // VerticalLayoutGroup
    public GameObject styleEntryPrefab; // Prefab del texto individual
    public TMP_Text totalPointsText;
    public TMP_Text rankText;
    public Animator rankAnimator; // Animator del texto o contenedor

    [Header("Configuración")]
    public float entryDuration = 3f;
    public float fadeOutTime = 0.5f;
    public float styleDecayRate = 10f; // puntos/segundo
    public int maxEntries = 5; // Máximo de entradas visibles

    [Header("Umbrales de rango")]
    public int rankC = 100;
    public int rankB = 250;
    public int rankA = 500;
    public int rankS = 800;
    public int rankSPlus = 1200;

    private int totalPoints = 0;
    private float stylePoints = 0;
    private string currentRank = "D";
    private Coroutine decayRoutine;

    private readonly List<GameObject> entries = new();

    public static StyleManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this.gameObject);
            return;
        }
        Instance = this;
    }
    
    void Start()
    {
        totalPointsText.text = "0";
        rankText.text = currentRank;
        rankAnimator.SetTrigger("D");
    }

    void Update()
    {
        // --- Controles de prueba ---
        if (Input.GetKeyDown(KeyCode.Alpha1))
            AddStyle(0);
        if (Input.GetKeyDown(KeyCode.Alpha2))
            AddStyle(1);
        if (Input.GetKeyDown(KeyCode.Alpha3))
            AddStyle(2);
        if (Input.GetKeyDown(KeyCode.Alpha4))
            AddStyle(3);
        if (Input.GetKeyDown(KeyCode.Alpha5))
            AddStyle(4);
        // ----------------------------
    }

    public void AddStyle(int id)
    {
        var data = database.GetById(id);
        if (data == null)
            return;

        // Actualizar puntajes
        totalPoints += data.points;
        totalPointsText.text = totalPoints.ToString();

        stylePoints += data.points;
        UpdateRank();

        // Reiniciar decaimiento
        if (decayRoutine != null)
            StopCoroutine(decayRoutine);
        decayRoutine = StartCoroutine(DecayStylePoints());

        // Crear entrada visual
        GameObject entryObj = Instantiate(styleEntryPrefab, contentParent);
        entryObj.SetActive(true);
        entryObj.transform.SetAsFirstSibling(); // Nueva entrada arriba
        TMP_Text entryText = entryObj.GetComponent<TMP_Text>();
        entryText.text = data.title;
        entryText.color = data.color;

        entries.Insert(0, entryObj);

        // Animación de aparición (palpitación rápida)
        StartCoroutine(PopInAnimation(entryObj.transform));

        // Control de límite máximo
        if (entries.Count > maxEntries)
        {
            GameObject oldest = entries[entries.Count - 1];
            entries.RemoveAt(entries.Count - 1);
            Destroy(oldest);
        }

        StartCoroutine(RemoveEntryAfter(entryObj, entryDuration));
    }

    private IEnumerator RemoveEntryAfter(GameObject entry, float delay)
    {
        yield return new WaitForSeconds(delay);

        TMP_Text text = entry.GetComponent<TMP_Text>();
        float t = 0;
        Color startColor = text.color;

        while (t < fadeOutTime)
        {
            t += Time.deltaTime;
            text.color = new Color(
                startColor.r,
                startColor.g,
                startColor.b,
                Mathf.Lerp(1f, 0f, t / fadeOutTime)
            );
            yield return null;
        }

        if (entries.Contains(entry))
            entries.Remove(entry);

        Destroy(entry);
    }

    private IEnumerator DecayStylePoints()
    {
        while (stylePoints > 0)
        {
            stylePoints -= styleDecayRate * Time.deltaTime;
            UpdateRank();
            yield return null;
        }

        stylePoints = 0;
        UpdateRank();
    }

    private void UpdateRank()
    {
        string newRank = "D";

        if (stylePoints >= rankSPlus)
            newRank = "S+";
        else if (stylePoints >= rankS)
            newRank = "S";
        else if (stylePoints >= rankA)
            newRank = "A";
        else if (stylePoints >= rankB)
            newRank = "B";
        else if (stylePoints >= rankC)
            newRank = "C";

        if (newRank != currentRank)
        {
            currentRank = newRank;
            rankText.text = newRank;
            TriggerRankAnimation(newRank);
        }
    }

    private void TriggerRankAnimation(string rank)
    {
        if (rankAnimator == null)
            return;

        rankAnimator.ResetTrigger("D");
        rankAnimator.ResetTrigger("C");
        rankAnimator.ResetTrigger("B");
        rankAnimator.ResetTrigger("A");
        rankAnimator.ResetTrigger("S");
        rankAnimator.ResetTrigger("S+");

        rankAnimator.SetTrigger(rank);
    }

    /// <summary>
    /// Efecto de aparición (palpitación rápida).
    /// </summary>
    private IEnumerator PopInAnimation(Transform target)
    {
        Vector3 originalScale = target.localScale;
        Vector3 peakScale = originalScale * 1.5f; // tamaño máximo
        float duration = 0.1f;
        float t = 0;

        // Crece
        while (t < duration)
        {
            t += Time.deltaTime;
            float scale = Mathf.Lerp(1f, 1.25f, t / duration);
            target.localScale = originalScale * scale;
            yield return null;
        }

        // Regresa
        t = 0;
        while (t < duration)
        {
            t += Time.deltaTime;
            float scale = Mathf.Lerp(1.25f, 1f, t / duration);
            target.localScale = originalScale * scale;
            yield return null;
        }

        target.localScale = originalScale;
    }
}
