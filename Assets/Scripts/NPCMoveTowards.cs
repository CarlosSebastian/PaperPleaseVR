using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Animations;

public class NPCMoveTowards : MonoBehaviour
{
    public Transform target;
    public Transform exitPoint;
    public float speed = 2f;
    public float rotationSpeed = 5f;

    enum State { GoingToTarget, Greeting, GivingDocuments, Waiting, Leaving}
    State currentState = State.GoingToTarget;


    [Header("Datos del NPC")]
    public NPCData npcData;

    public NPCManager manager;

    Animator NPCAnim;

    // Start is called before the first frame update
void Start()
    {
        NPCAnim = GetComponentInChildren<Animator>();

        // Trabajamos sobre una COPIA en runtime para NO modificar el asset NPCData original.
        // Así la interrogación (pedir un documento olvidado) ya no altera los datos guardados del NPC.
        if (npcData != null)
            npcData = Instantiate(npcData);
    }



    // Update is called once per frame
    void Update()
    {
        MoveLogic();
    }

    public void SetDecision(bool accepted) 
    {
        if (currentState != State.Waiting) return;

        NPCAnim.SetBool("IsWaiting", false);
        NPCAnim.SetBool("IsLeaving", true);

        // Elegir destino segun decision
        if (accepted) { exitPoint = manager.acceptExitPoint; }
        else { exitPoint = manager.rejectExitPoint; }

        currentState = State.Leaving;
    }

    void MoveLogic()
    {
        switch (currentState)
        {
            case State.GoingToTarget:
                MoveTo(target.position);

                if (Vector3.Distance(transform.position, target.position) < 0.1f)
                {
                    currentState = State.GivingDocuments;

                    NPCAnim.SetFloat("Speed", 0f);
                    NPCAnim.SetTrigger("GiveDocuments");

                    // --- ACCIONES EN PARALELO ---

                    // 1. Decir la frase por escrito inmediatamente
                    InterrogationManager interrogation = FindObjectOfType<InterrogationManager>();
                    if (interrogation != null)
                    {
                        interrogation.initialInteraction();
                    }

                    // 2. Procesar la entrega f�sica de documentos en el caj�n
                    OnDocumentsGiven();
                }
                break;

            case State.Waiting:
                // NO HACE NADA -> espera decision
                break;

            case State.Leaving:
                MoveTo(exitPoint.position);
                if (Vector3.Distance(transform.position, exitPoint.position) < 0.1f)
                {
                    FinishNPC();
                }
                break;
        }
    }

    void MoveTo(Vector3 destination)
    {
        Vector3 direction = (destination - transform.position).normalized;
        direction.y = 0;
        transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);
        float distance = Vector3.Distance(transform.position, destination);
        if (direction != Vector3.zero) {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }


        NPCAnim.SetFloat("Speed", distance > 0.1f ? 1f : 0f);
    }

    void NotifyDocuments()
    {
        if (npcData == null) return;

        // 1. Deliver documents physically into the drawer via the manager first!
        // This instantiates the prefabs in the scene so their renderers exist.
        if (manager != null)
        {
            manager.DeliverDocumentsToDrawer(npcData);
        }

        // 2. Now update the dynamic data and cover textures of the spawned documents.
        DynamicDAI dai = FindObjectOfType<DynamicDAI>();
        if (dai != null)
            dai.UpdateDAI(npcData);

        if (npcData.hasPassport)
        {
            DynamicPassport passport = FindObjectOfType<DynamicPassport>();
            if (passport != null)
                passport.UpdatePassport(npcData.passport);
        }

        if (npcData.hasWorkPass)
        {
            DynamicWorkPass workPass = FindObjectOfType<DynamicWorkPass>();
            if (workPass != null)
                workPass.UpdateWorkPass(npcData);
        }

        if (npcData.hasEntryPermit)
        {
            DynamicEntryPermit entryPermit = FindObjectOfType<DynamicEntryPermit>();
            if (entryPermit != null)
                entryPermit.UpdateEntryPermit(npcData);
        }
    }

    public void OnDocumentsGiven()
    { 
        
        if(currentState != State.GivingDocuments) return;
        
        NotifyDocuments();

        if (manager != null)
        {
            manager.OnNPCArrivedAtFront();
        }


        currentState = State.Waiting;
        NPCAnim.SetBool("IsWaiting", true);

        
    }

    void FinishNPC()
    {
        manager.OnNPCFinished();
        Destroy(gameObject);
    }





void OnDestroy()
    {
        // Liberar la copia runtime del NPCData para no acumular instancias en memoria.
        if (npcData != null && npcData.name.EndsWith("(Clone)"))
            Destroy(npcData);
    }
}
