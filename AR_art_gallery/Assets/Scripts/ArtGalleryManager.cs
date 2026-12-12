using UnityEngine;
using UnityEngine.UI;

public class ArtGalleryManager : MonoBehaviour
{
    [Header("Les 3 Textes (0 = Mona Lisa, 1 = The Starry Night, 2 = The Scream)")]
    [TextArea(3, 6)]
    public string[] descriptions = new string[3]
    {
        "Mona Lisa — Leonardo da Vinci (vers 1503–1519) : Portrait au sourire énigmatique, chef-d'œuvre de la Renaissance italienne.",
        "The Starry Night — Vincent van Gogh (1889) : Ciel nocturne tourbillonnant, emblème du style expressif de Van Gogh.",
        "The Scream — Edvard Munch (1893) : Figure angoissée sur un ciel rouge, icône de l'expressionnisme."
    };

    [Header("Les 3 Sons (0 = Mona Lisa, 1 = The Starry Night, 2 = The Scream)")]
    public AudioClip[] sounds;

    [Header("UI & Audio")]
    public Text infoText;
    public AudioSource audioSource;

    private int currentIndex = -1;

    void Start()
    {
        if (infoText != null)
        {
            infoText.text = "Scannez une œuvre (Mona Lisa, Starry Night ou The Scream) ou appuyez sur un bouton.";
        }
    }

    // Relier aux 3 boutons UI (On Click) OU à Vuforia (On Target Found) :
    // 0 = Mona Lisa | 1 = The Starry Night | 2 = The Scream
    public void SelectArtwork(int index)
    {
        if (index < 0) return;
        currentIndex = index;

        if (infoText != null && index < descriptions.Length)
        {
            infoText.text = descriptions[index];
        }

        if (audioSource != null && index < sounds.Length && sounds[index] != null)
        {
            audioSource.Stop();
            audioSource.clip = sounds[index];
            audioSource.Play();
        }
    }

    // Coupe le son seulement si c'est l'œuvre actuellement active qui quitte la caméra
    public void StopSoundForTarget(int index)
    {
        if (currentIndex == index && audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
    }

    public void StopSound()
    {
        if (audioSource != null && audioSource.isPlaying)
        {
            audioSource.Stop();
        }
    }
}
