using UnityEngine;

/// <summary>
/// Componente auxiliar que se añade automaticamente al objeto que tiene
/// el Rigidbody cuando este NO es el mismo objeto que el RespawnPoint.
/// Reenvia los eventos de colision al RespawnPoint correspondiente.
/// No debe añadirse manualmente; RespawnPoint lo gestiona solo.
/// </summary>
public class RespawnCollisionRelay : MonoBehaviour
{
    [HideInInspector] public RespawnPoint owner;

    private void OnCollisionEnter(Collision collision)
    {
        if (owner != null)
            owner.HandleContact(collision.collider);
    }
}
