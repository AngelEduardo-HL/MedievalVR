using UnityEngine;

public class Sounds : MonoBehaviour
{
    public AudioSource selectSound;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void SelectOptionSound()
    {
        selectSound.Play();
    }

}
