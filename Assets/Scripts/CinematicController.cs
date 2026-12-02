using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

/// <summary>
/// Reproduce la cinematica al iniciar. Apaga los controles del jugador y
/// mantiene apagados los spawners hasta que termina (o se salta con Espacio).
/// Si las listas estan vacias, busca los scripts automaticamente en la escena:
/// no hace falta arrastrar nada.
/// </summary>
public class CinematicController : MonoBehaviour
{
    [Header("Cinematica")]
    public PlayableDirector director;

    [Header("Se apagan durante la cinematica (vacio = automatico)")]
    public Behaviour[] disableDuringCinematic;

    [Header("Se encienden al terminar (vacio = automatico)")]
    public Behaviour[] enableAfterCinematic;

    [Header("Opcional")]
    public GameObject skipHintUI;

    private bool[] previousStates;
    private bool finished;

    private void Awake()
    {
        if (director == null) director = GetComponent<PlayableDirector>();
        if (director != null) director.playOnAwake = false;

        // Busqueda automatica si no se asigno nada en el Inspector
        if (disableDuringCinematic == null || disableDuringCinematic.Length == 0)
        {
            disableDuringCinematic = new Behaviour[]
            {
                FindFirstObjectByType<PlayerMovement>(FindObjectsInactive.Include),
                FindFirstObjectByType<CameraController>(FindObjectsInactive.Include),
                FindFirstObjectByType<ChalanMeleePush>(FindObjectsInactive.Include),
                FindFirstObjectByType<PlayerCarry>(FindObjectsInactive.Include)
            };
        }

        if (enableAfterCinematic == null || enableAfterCinematic.Length == 0)
        {
            enableAfterCinematic = new Behaviour[]
            {
                FindFirstObjectByType<EnemySpawner>(FindObjectsInactive.Include),
                FindFirstObjectByType<FoodSpawner>(FindObjectsInactive.Include)
            };
        }

        // Los spawners se mantienen apagados desde el inicio (antes de su Start)
        foreach (Behaviour b in enableAfterCinematic)
            if (b != null) b.enabled = false;
    }

    private void Start()
    {
        if (director == null)
        {
            Debug.LogError("CinematicController: falta el PlayableDirector");
            FinishCinematic();
            return;
        }

        previousStates = new bool[disableDuringCinematic.Length];
        for (int i = 0; i < disableDuringCinematic.Length; i++)
        {
            if (disableDuringCinematic[i] == null) continue;
            previousStates[i] = disableDuringCinematic[i].enabled;
            disableDuringCinematic[i].enabled = false;
        }

        if (skipHintUI != null) skipHintUI.SetActive(true);

        director.stopped += OnDirectorStopped;
        director.Play();
    }

    private void Update()
    {
        if (finished || director == null) return;

        // Respaldo para Wrap Mode = Hold: revisa el tiempo manualmente
        bool reachedEnd = director.duration > 0 && director.time >= director.duration - 0.05;
        bool skip = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;

        if (reachedEnd || skip)
        {
            director.Stop();
            FinishCinematic();
        }
    }

    private void OnDirectorStopped(PlayableDirector d)
    {
        FinishCinematic();
    }

    private void FinishCinematic()
    {
        if (finished) return;
        finished = true;

        if (previousStates != null)
        {
            for (int i = 0; i < disableDuringCinematic.Length; i++)
                if (disableDuringCinematic[i] != null)
                    disableDuringCinematic[i].enabled = previousStates[i];
        }

        foreach (Behaviour b in enableAfterCinematic)
            if (b != null) b.enabled = true;

        if (skipHintUI != null) skipHintUI.SetActive(false);
    }

    private void OnDestroy()
    {
        if (director != null) director.stopped -= OnDirectorStopped;
    }
}
