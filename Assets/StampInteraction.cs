using UnityEngine;
using Oculus.Interaction;

public class SelloFronterizo : MonoBehaviour {
    [SerializeField] private AudioSource soundEffect;
    [SerializeField] private GameObject stampMarkPrefab;

    private void OnCollisionEnter(Collision collision) {
        if (collision.gameObject.CompareTag("Pasaporte")) {
            soundEffect.Play();

            ContactPoint contact = collision.contacts[0];
            Instantiate(stampMarkPrefab, contact.point, Quaternion.LookRotation(contact.normal));

            Debug.Log("Documento sellado físicamente.");
        }
    }
}
























