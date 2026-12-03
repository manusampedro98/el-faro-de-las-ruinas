using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    // =================== SINGLETON ===================
    [Header("Singleton")]
    public static GameManager Instance;

    // =================== DEBUG ===================
    [Header("Debug")]
    [SerializeField] private bool debugLogs = false;

    // =================== SCORE ===================
    [Header("Score")]
    public int Score { get; private set; }
    public event Action<int> OnScoreChanged;

    // =================== PLAYER PREFS KEYS ===================
    private const string MUSIC_KEY = "MusicVolume";
    private const string SFX_KEY = "SfxVolume";

    // =================== AUDIO ===================
    [Header("Audio - Música")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip backgroundMusic;

    [Header("Audio - SFX")]
    [SerializeField] private AudioSource sfxSource;

    [Header("Audio - Volúmenes")]
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;

    // =================== UI ===================
    [Header("UI - Panels")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject winPanel;

    // =================== STATE ===================
    private bool hasWon;

    // =================== PROPERTIES ===================
    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;

    // Inicializa singleton, carga volúmenes y arranca el audio.
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicVolume = PlayerPrefs.GetFloat(MUSIC_KEY, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SFX_KEY, sfxVolume);

        InitMusic();
        ApplySfxVolume();
    }

    // Configura y reproduce la música de fondo.
    private void InitMusic()
    {
        if (musicSource == null)
            musicSource = GetComponent<AudioSource>();

        if (musicSource == null || backgroundMusic == null)
        {
            // Debug.LogWarning("GameManager: Falta asignar AudioSource o BackgroundMusic.");
            return;
        }

        musicSource.clip = backgroundMusic;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = musicVolume;

        if (!musicSource.isPlaying)
            musicSource.Play();
    }

    // Aplica el volumen actual a la fuente de SFX.
    private void ApplySfxVolume()
    {
        if (sfxSource != null)
        {
            sfxSource.spatialBlend = 0f;
            sfxSource.volume = sfxVolume;
        }
    }

    // Actualiza el volumen de música (slider) y lo guarda.
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);

        if (musicSource != null)
            musicSource.volume = musicVolume;

        PlayerPrefs.SetFloat(MUSIC_KEY, musicVolume);
        PlayerPrefs.Save();
    }

    // Actualiza el volumen de SFX (slider) y lo guarda.
    public void SetSfxVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        ApplySfxVolume();

        PlayerPrefs.SetFloat(SFX_KEY, sfxVolume);
        PlayerPrefs.Save();
    }

    // Reproduce un sonido puntual respetando el volumen de SFX.
    public void PlaySfx(AudioClip clip)
    {
        if (clip == null) return;

        if (sfxSource == null)
            sfxSource = GetComponent<AudioSource>();

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.spatialBlend = 0f;
        }

        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    // Suma puntos y notifica a la UI si hace falta.
    public void AddPoints(int amount)
    {
        Score += amount;

        /*
        if (debugLogs)
            Debug.Log("Score actual: " + Score);
        */

        OnScoreChanged?.Invoke(Score);
    }

    // Activa el panel de Game Over y pausa el juego.
    public void GameOver()
    {
        Time.timeScale = 0f;

        if (gameOverPanel != null)
            gameOverPanel.SetActive(true);
    }

    // Permite asignar el panel de Win desde otra escena o script.
    public void SetWinPanel(GameObject panel)
    {
        winPanel = panel;
    }

    // Activa el panel de Win una sola vez y pausa el juego.
    public void Win()
    {
        if (hasWon) return;

        hasWon = true;
        Time.timeScale = 0f;

        if (winPanel != null)
            winPanel.SetActive(true);
    }
}

