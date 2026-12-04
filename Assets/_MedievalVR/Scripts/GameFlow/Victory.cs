using UnityEngine;

public class Victory : MonoBehaviour
{
    public GameObject[] VFXGameObjects;
    public ParticleSystem[] fireworkParticles;
    public ParticleSystem[] confettiParticles;
    public AudioSource[] victorySound;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        foreach (var vfx in VFXGameObjects)
        {
            vfx.SetActive(false);
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void PlayFireworks()
    {
        //foreach (var vfx in VFXGameObjects)
        //{
        //    vfx.SetActive(true);
        //}

        foreach (var firework in fireworkParticles)
        {
            firework.Play();
        }

        //foreach (var sound in victorySound)
        //{
        //    sound.Play();
        //}
    }

    public void PlayConfetti()
    {
        foreach (var vfx in VFXGameObjects)
        {
            vfx.SetActive(true);
        }
        foreach (var confetti in confettiParticles)
        {
            confetti.Play();
        }
    }


}
