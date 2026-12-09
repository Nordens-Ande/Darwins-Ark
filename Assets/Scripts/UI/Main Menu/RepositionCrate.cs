using UnityEngine;

public class RepositionCrate : MonoBehaviour
{

    [SerializeField] private Transform spawnPosition;
    [SerializeField] private float heightToRespawn = 0f;

    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if (transform.position.y < heightToRespawn)
            transform.position = spawnPosition.position;
    }
}
