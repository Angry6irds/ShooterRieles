using UnityEngine;

public class LinearProjectile : MonoBehaviour
{
    public float speed = 50f;
    public float lifetime = 3f;

    void Start()
    {
        Destroy(gameObject, lifetime); 
    }

    void Update()
    {
        transform.Translate(Vector3.forward * speed * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        Debug.Log("Impacto en: " + other.name);
        Destroy(gameObject);
    }
}