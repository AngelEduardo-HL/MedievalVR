using UnityEngine;

public class Citizen : MonoBehaviour
{
    public GameObject[] citizenPrefab;
    public Material[] citizenMaterial; //Instanciar el material para que cada ciudadano tenga un color random
    public Transform arenaCenter;

    public int rows = 5;
    public int columns = 10;
    public float spacing = 1.5f;


    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        CreateCitizens();
        DressCitizen();
        AnimateCitizen();
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    void CreateCitizens()
    {
        //Instanciar un ciudadano en cada posición de la grilla
        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < columns; j++)
            {
                Vector3 position = new Vector3(i * spacing, 0, j * spacing);
                GameObject citizen = Instantiate(citizenPrefab[Random.Range(0, citizenPrefab.Length)], position, Quaternion.identity);
                citizen.transform.parent = arenaCenter;
                citizen.GetComponent<Renderer>().material = citizenMaterial[Random.Range(0, citizenMaterial.Length)];
            }
        }
    }

    void DressCitizen()
    {

    }

    void AnimateCitizen()
    {
    }




}
