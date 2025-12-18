using UnityEngine;

public class KillStreakTester : MonoBehaviour
{
    [Header("Jugador a testear")]
    public GameObject testPlayer;

    [Header("Víctima simulada")]
    public GameObject dummyVictim;

    [Header("Tecla para sumar kill")]
    public KeyCode addKillKey = KeyCode.K;

    [Header("Tecla para simular fin de partida")]
    public KeyCode endMatchKey = KeyCode.M;

    private void Start()
    {
        // Asegura que los jugadores estén registrados
        if (StatsManager.Instance != null)
        {
            if (testPlayer != null) StatsManager.Instance.RegisterPlayer(testPlayer);
            if (dummyVictim != null) StatsManager.Instance.RegisterPlayer(dummyVictim);
        }
    }

    private void Update()
    {
        if (StatsManager.Instance == null) return;

        // Simula una kill
        if (Input.GetKeyDown(addKillKey))
        {
            if (testPlayer != null && dummyVictim != null)
            {
                StatsManager.Instance.RegisterKill(testPlayer, dummyVictim);
                Debug.Log($"[Tester] Simulada kill de {testPlayer.name} → {dummyVictim.name}");
            }
        }
    }
}
