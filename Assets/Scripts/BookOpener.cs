using MegaBook;
using Oculus.Interaction;
using UnityEngine;

namespace Oculus.Interaction.HandGrab
{
    [ExecuteInEditMode]
    public class BookOpener : MonoBehaviour, ITransformer
    {
        public MegaBookBuilder bookHelper;
        public new BoxCollider collider;
        public Rigidbody rb;
        public AudioSource close, startFlip, endFlip, open;
        private AudioSource[] audioSources;
        private IGrabbable _grabbable;
        private HandGrabInteractable _grabInteractable;
        private BoxCollider parentCollider;
        private Vector3 childLocalPos;

        private float colliderBaseX, colliderBaseZ, colliderBaseZC;
        private bool isOpen = false;

        [Tooltip("Physical hand swipe distance in meters required to flip a page.")]
        public float swipeDistance = 0.25f;

        [Tooltip("If true, turns pages one by one. If false, opens the entire book in one smooth pull.")]
        public bool swipePageByPage = true;

        [Tooltip("Extra collider width added when the book is fully open.")]
        public float openWidthOffset = 0.72f;

        [Tooltip("Collider length change subtracted when the book is fully open.")]
        public float openLengthOffset = 0.0f;

        [Tooltip("Collider center Z shift applied when the book is fully open.")]
        public float openCenterZOffset = 0.0f;

        [Header("Estabilización de Colisionadores")]
        [Tooltip("Factor por el cual se multiplica la altura del colisionador de hojas en Awake para evitar pérdidas de agarre.")]
        public float heightMultiplier = 3.5f;

        private bool kinematicSaved = false;

        private float parentColliderYCenter;
        private float parentColliderYSize;
        private bool parentColliderYInitialized = false;

        public struct Point
        {
            public float X;
            public float Y;

            public Point(float x, float y) { X = x; Y = y; }

            public static Point operator *(float scalar, Point point)
                => new Point(scalar * point.X, scalar * point.Y);

            public static Point operator +(Point p1, Point p2)
                => new Point(p1.X + p2.X, p1.Y + p2.Y);
        }

        void Awake()
        {
            bookHelper = GetComponentInParent<MegaBookBuilder>();
            if (bookHelper != null)
            {
                bookHelper.changespineangle = true;
            }
            collider   = GetComponent<BoxCollider>();
            rb         = transform.root.GetComponent<Rigidbody>();
            parentCollider = transform.root.GetComponent<BoxCollider>();

            if (Application.isPlaying)
            {
                audioSources = GetComponents<AudioSource>();
                if (audioSources != null)
                {
                    if (audioSources.Length > 0) close = audioSources[0];
                    if (audioSources.Length > 1) startFlip = audioSources[1];
                    if (audioSources.Length > 2) endFlip = audioSources[2];
                    if (audioSources.Length > 3) open = audioSources[3];
                }

                // parentCollider NOT set: each HGI keeps its own independently-sized collider.
                // SyncParentCollider() would overwrite the small grab collider with the large
                // page-turn collider at runtime, causing both interactions to use the same zone.

                colliderBaseX  = collider.size.x;
                colliderBaseZ  = collider.size.z;
                colliderBaseZC = collider.center.z;

                // Hacer el colisionador de hojas más alto en Awake para prevenir pérdida de agarre
                collider.size = new Vector3(collider.size.x, collider.size.y * heightMultiplier, collider.size.z);

                // Initialize collider size based on starting page
                if (bookHelper != null && bookHelper.page > bookHelper.MinPageVal() + 0.1f && bookHelper.page < bookHelper.MaxPageVal() - 0.1f)
                {
                    collider.size   = new Vector3(colliderBaseX + openWidthOffset, collider.size.y, colliderBaseZ - openLengthOffset);
                    float pageNormalized = Mathf.InverseLerp(bookHelper.MinPageVal(), bookHelper.MaxPageVal(), bookHelper.page);
                    collider.center = new Vector3((0.5f - pageNormalized) * colliderBaseX, collider.center.y, colliderBaseZC - openCenterZOffset);
                    isOpen = true;
                }

                InitializeRigidbodies();
            }
        }

        void Start()
        {
            if (Application.isPlaying)
            {
                // Esperar 1 frame para asegurar que el Start de Oculus ya corrió y sobrescribió los Colliders,
                // y luego forzar nuestros Colliders correctos (evitando conflicto de agarre en la raíz).
                StartCoroutine(InitializeCollidersDeferred());
            }
        }

        private System.Collections.IEnumerator InitializeCollidersDeferred()
        {
            yield return null;
            InitializeColliders();
            ResizeGrabColliders();
            InitializeParentColliderY();
        }

        private void InitializeParentColliderY()
        {
            if (parentCollider != null)
            {
                float minY = 0f;
                float maxY = 0f;
                bool foundBounds = false;

                var renderers = transform.root.GetComponentsInChildren<Renderer>();
                foreach (var r in renderers)
                {
                    if (r is SkinnedMeshRenderer || r is MeshRenderer)
                    {
                        string name = r.gameObject.name.ToLower();
                        if (name.Contains("grabvolume") || name.Contains("headband") || name.Contains("fabric") || name.Contains("binding"))
                        {
                            continue;
                        }

                        Bounds b = r.bounds;
                        Vector3 localMin = transform.root.InverseTransformPoint(b.min);
                        Vector3 localMax = transform.root.InverseTransformPoint(b.max);

                        if (!foundBounds)
                        {
                            minY = Mathf.Min(localMin.y, localMax.y);
                            maxY = Mathf.Max(localMin.y, localMax.y);
                            foundBounds = true;
                        }
                        else
                        {
                            minY = Mathf.Min(minY, localMin.y, localMax.y);
                            maxY = Mathf.Max(maxY, localMin.y, localMax.y);
                        }
                    }
                }

                if (foundBounds)
                {
                    minY -= 0.002f;
                    maxY += 0.002f;

                    parentColliderYSize = maxY - minY;
                    parentColliderYCenter = minY + parentColliderYSize * 0.5f;
                    parentColliderYInitialized = true;

                    parentCollider.center = new Vector3(parentCollider.center.x, parentColliderYCenter, parentCollider.center.z);
                    parentCollider.size = new Vector3(parentCollider.size.x, parentColliderYSize, parentCollider.size.z);
                }
                else
                {
                    parentColliderYCenter = parentCollider.center.y;
                    parentColliderYSize = parentCollider.size.y;
                    parentColliderYInitialized = true;
                }
            }
        }

        private void ResizeGrabColliders()
        {
            if (rb != null)
            {
                // Agrandar colisionador del lomo (SpineGrabCollider) a 5cm
                Transform spine = rb.transform.Find("SpineGrabCollider");
                if (spine != null)
                {
                    BoxCollider col = spine.GetComponent<BoxCollider>();
                    if (col != null)
                    {
                        col.size = new Vector3(Mathf.Max(col.size.x, 0.05f), Mathf.Max(col.size.y, 0.05f), col.size.z);
                    }
                }

                // Agrandar colisionador de la contratapa (BackCoverGrabCollider) a 4cm
                Transform backCover = rb.transform.Find("BackCoverGrabCollider");
                if (backCover != null)
                {
                    BoxCollider col = backCover.GetComponent<BoxCollider>();
                    if (col != null)
                    {
                        col.size = new Vector3(col.size.x, Mathf.Max(col.size.y, 0.04f), col.size.z);
                    }
                }
            }
        }

        private void InitializeRigidbodies()
        {
            // 1. Configurar Rigidbodies en Awake para que Oculus no lance excepción de aserción en su Start()
            var volHgi = GetComponent<HandGrabInteractable>();
            var volGi = GetComponent<GrabInteractable>();
            var volGrabbable = GetComponent<Grabbable>();
            var volPhysicsGrabbable = GetComponent<PhysicsGrabbable>();
            var mediumRootRb = GetComponentInParent<Rigidbody>();

            if (mediumRootRb != null)
            {
                if (volHgi != null)
                {
                    ForceSetInteractableRigidbody(volHgi, mediumRootRb);
                    ForceSetInteractablePhysicsGrabbable(volHgi, null); // Evitar que use el PhysicsGrabbable del padre
                }
                if (volGi != null)
                {
                    ForceSetGrabInteractableRigidbody(volGi, mediumRootRb);
                    ForceSetGrabInteractablePointable(volGi, volGrabbable);
                }
                if (volGrabbable != null)
                {
                    ForceSetGrabbableRigidbody(volGrabbable, mediumRootRb);
                }
                if (volPhysicsGrabbable != null)
                {
                    ForceSetPhysicsGrabbableRigidbody(volPhysicsGrabbable, mediumRootRb);
                }
            }

            if (rb != null)
            {
                var rootGi = rb.GetComponent<GrabInteractable>();
                if (rootGi != null)
                {
                    ForceSetGrabInteractableRigidbody(rootGi, rb);
                    var rootGrabbable = rb.GetComponent<Grabbable>();
                    ForceSetGrabInteractablePointable(rootGi, rootGrabbable);
                }
            }
        }

        private void InitializeColliders()
        {
            var volHgi = GetComponent<HandGrabInteractable>();
            if (volHgi != null && collider != null)
            {
                ForceSetInteractableColliders(volHgi, collider);
                volHgi.enabled = true;
            }

            var volGi = GetComponent<GrabInteractable>();
            if (volGi != null)
            {
                volGi.enabled = true;
            }

            var volPhysicsGrabbable = GetComponent<PhysicsGrabbable>();
            if (volPhysicsGrabbable != null)
            {
                volPhysicsGrabbable.enabled = false;
            }

            if (rb != null)
            {
                var rootHgi = rb.GetComponent<HandGrabInteractable>();
                if (rootHgi != null)
                {
                    // Buscar SpineGrabCollider y BackCoverGrabCollider en los hijos de la raíz.
                    // Si existen, forzamos al interactor raíz a escuchar SOLO a esos dos colisionadores,
                    // evitando que escuche al colisionador de las páginas (GrabVolume) y previniendo el conflicto.
                    var spine = rb.transform.Find("SpineGrabCollider");
                    var backCover = rb.transform.Find("BackCoverGrabCollider");

                    System.Collections.Generic.List<Collider> rootColliders = new System.Collections.Generic.List<Collider>();
                    if (spine != null)
                    {
                        var col = spine.GetComponent<Collider>();
                        if (col != null) rootColliders.Add(col);
                    }
                    if (backCover != null)
                    {
                        var col = backCover.GetComponent<Collider>();
                        if (col != null) rootColliders.Add(col);
                    }

                    if (rootColliders.Count > 0)
                    {
                        ForceSetInteractableCollidersMultiple(rootHgi, rootColliders.ToArray());
                    }
                    else if (parentCollider != null)
                    {
                        ForceSetInteractableColliders(rootHgi, parentCollider);
                    }
                }

                var rootGi = rb.GetComponent<GrabInteractable>();
                if (rootGi != null)
                {
                    rootGi.enabled = true;
                }
            }

            SyncParentCollider();
        }

        private void ForceSetInteractableRigidbody(HandGrabInteractable interactable, Rigidbody rbToSet)
        {
            if (interactable == null) return;
            try
            {
                var field = typeof(HandGrabInteractable).GetField("_rigidbody", 
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(interactable, rbToSet);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[BookOpener] Failed to force set Rigidbody on HandGrabInteractable: " + e.Message);
            }
        }

        private void ForceSetInteractableColliders(HandGrabInteractable interactable, Collider colliderToSet)
        {
            if (interactable == null) return;
            try
            {
                var field = typeof(HandGrabInteractable).GetField("<Colliders>k__BackingField", 
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(interactable, new Collider[] { colliderToSet });
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[BookOpener] Failed to force set Colliders on HandGrabInteractable: " + e.Message);
            }
        }

        private void ForceSetInteractableCollidersMultiple(HandGrabInteractable interactable, Collider[] collidersToSet)
        {
            if (interactable == null) return;
            try
            {
                var field = typeof(HandGrabInteractable).GetField("<Colliders>k__BackingField", 
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(interactable, collidersToSet);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[BookOpener] Failed to force set multiple Colliders on HandGrabInteractable: " + e.Message);
            }
        }

        private void ForceSetInteractablePhysicsGrabbable(HandGrabInteractable interactable, PhysicsGrabbable pgToSet)
        {
            if (interactable == null) return;
            try
            {
                var field = typeof(HandGrabInteractable).GetField("_physicsGrabbable", 
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(interactable, pgToSet);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[BookOpener] Failed to force set PhysicsGrabbable on HandGrabInteractable: " + e.Message);
            }
        }

        private void ForceSetGrabbableRigidbody(Grabbable grabbable, Rigidbody rbToSet)
        {
            if (grabbable == null) return;
            try
            {
                var field = typeof(Grabbable).GetField("_rigidbody", 
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(grabbable, rbToSet);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[BookOpener] Failed to force set Rigidbody on Grabbable: " + e.Message);
            }
        }

        private void ForceSetPhysicsGrabbableRigidbody(PhysicsGrabbable physicsGrabbable, Rigidbody rbToSet)
        {
            if (physicsGrabbable == null) return;
            try
            {
                var field = typeof(PhysicsGrabbable).GetField("_rigidbody", 
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(physicsGrabbable, rbToSet);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[BookOpener] Failed to force set Rigidbody on PhysicsGrabbable: " + e.Message);
            }
        }

        private void ForceSetGrabInteractableRigidbody(GrabInteractable interactable, Rigidbody rbToSet)
        {
            if (interactable == null) return;
            try
            {
                var field = typeof(GrabInteractable).GetField("_rigidbody", 
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(interactable, rbToSet);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[BookOpener] Failed to force set Rigidbody on GrabInteractable: " + e.Message);
            }
        }

        private void ForceSetGrabInteractablePointable(GrabInteractable interactable, IPointableElement pointableToSet)
        {
            if (interactable == null) return;
            try
            {
                var field = typeof(GrabInteractable).GetField("_pointableElement", 
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(interactable, pointableToSet);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("[BookOpener] Failed to force set PointableElement on GrabInteractable: " + e.Message);
            }
        }

        private float GetOpenRatio()
        {
            if (bookHelper == null) return 0f;
            float page = bookHelper.page;
            float min = bookHelper.MinPageVal();
            float max = bookHelper.MaxPageVal();
            
            if (page <= min) return 0f;
            if (page >= max) return 0f;
            
            // Opening from front cover to first page spread
            if (page < 0f)
            {
                return Mathf.InverseLerp(min, 0f, page);
            }
            // Closing from last page spread to back cover
            if (page > max - 1f)
            {
                return Mathf.InverseLerp(max, max - 1f, page);
            }
            
            // Fully open on any intermediate page
            return 1f;
        }

        private float GetShiftDirection()
        {
            if (bookHelper == null) return 1f;
            float page = bookHelper.page;
            float mid = (bookHelper.MinPageVal() + bookHelper.MaxPageVal()) * 0.5f;
            return page > mid ? -1f : 1f;
        }

        private void SyncParentCollider()
        {
            if (parentCollider != null && collider != null)
            {
                // Preserve original Y center and Y size of parentCollider
                float originalCenterY = parentColliderYInitialized ? parentColliderYCenter : parentCollider.center.y;
                float originalSizeY = parentColliderYInitialized ? parentColliderYSize : parentCollider.size.y;

                // Convert child collider's center and size to parent's local space
                Vector3 worldCenter = collider.transform.TransformPoint(collider.center);
                parentCollider.center = parentCollider.transform.InverseTransformPoint(worldCenter);

                Vector3 worldSize = Vector3.Scale(collider.size, collider.transform.lossyScale);
                Vector3 parentLossy = parentCollider.transform.lossyScale;
                parentCollider.size = new Vector3(
                    parentLossy.x != 0 ? worldSize.x / parentLossy.x : 0,
                    parentLossy.y != 0 ? worldSize.y / parentLossy.y : 0,
                    parentLossy.z != 0 ? worldSize.z / parentLossy.z : 0
                );

                // Restore Y center and Y size to prevent vertical clipping issues
                parentCollider.center = new Vector3(parentCollider.center.x, originalCenterY, parentCollider.center.z);
                parentCollider.size = new Vector3(parentCollider.size.x, originalSizeY, parentCollider.size.z);
            }
        }

        public void Initialize(IGrabbable grabbable)
        {
            _grabbable        = grabbable;
            _grabInteractable = grabbable.Transform.GetComponent<HandGrabInteractable>();
        }

        private float startPage;
        private float startX;
        private bool originalSnap;
        private float originalTurnTime;

        public void BeginTransform()
        {
            // Congelar el Rigidbody de la raíz para anclar el libro a la mesa y evitar deslizamientos
            if (rb != null && !kinematicSaved)
            {
                rb.LockKinematic();
                kinematicSaved = true;
            }

            startPage = bookHelper.page;
            if (_grabbable.GrabPoints.Count > 0) {
                startX = bookHelper.transform.InverseTransformPoint(_grabbable.GrabPoints[0].position).x;
            }

            // Save and override Snap and turntime to make the dragging follow the hand instantly
            originalSnap = bookHelper.Snap;
            originalTurnTime = bookHelper.turntime;

            bookHelper.Snap = false;
            bookHelper.turntime = 0.05f; 

            if (startFlip != null) startFlip.Play();
        }

        public void UpdateTransform()
        {
            if (_grabbable.GrabPoints.Count > 0) {
                if (swipePageByPage)
                {
                    float currentX = bookHelper.transform.InverseTransformPoint(_grabbable.GrabPoints[0].position).x;
                    float deltaX = currentX - startX;
                    
                    // Convert the local delta X to world meters
                    float worldDeltaX = deltaX * bookHelper.transform.lossyScale.x;
                    float pageDelta = -worldDeltaX / swipeDistance;
                    
                    // Forzamos a que en un solo "agarre" máximo se pase EXACTAMENTE 1 hoja
                    pageDelta = Mathf.Clamp(pageDelta, -1.0f, 1.0f);
                    
                    bookHelper.page = startPage + pageDelta;
                    bookHelper.page = Mathf.Clamp(bookHelper.page, bookHelper.MinPageVal(), bookHelper.MaxPageVal());
                }
                else
                {
                    // Get hand position in local space of the book
                    Vector3 localHand = bookHelper.transform.InverseTransformPoint(_grabbable.GrabPoints[0].position);
                    
                    // Book local width is ~0.5. Right edge is ~0.25, Left edge is ~-0.25.
                    // We map local X from right (closed) to left (open).
                    // Use slightly smaller bounds so you don't have to pull all the way to the absolute edge.
                    float openAmount = Mathf.InverseLerp(0.2f, -0.2f, localHand.x);
                    
                    // Escribimos en page (el objetivo) — MegaBook anima Flip automáticamente
                    // Mapeamos openAmount (0-1) al rango de páginas del libro
                    bookHelper.page = Mathf.Lerp(bookHelper.MinPageVal(), bookHelper.MaxPageVal(), openAmount);
                }
            }

            // NOTA: Se elimina la reubicación/redimensionamiento en tiempo real del colisionador de hojas
            // durante el arrastre (UpdateTransform) para evitar que se desalinee de la mano física (efecto torque/giro).
            // La actualización se hará únicamente al soltar (en EndTransform).
        }

        public void EndTransform()
        {
            // Restaurar estado cinemático original del libro
            if (rb != null && kinematicSaved)
            {
                rb.UnlockKinematic();
                kinematicSaved = false;
            }

            // Restore original book properties so it snaps/closes slowly
            bookHelper.Snap = originalSnap;
            bookHelper.turntime = originalTurnTime;
            
            if (swipePageByPage)
            {
                // Cuando sueltas, redondeamos a la página entera más cercana para que haga el "snap" de 1 sola hoja
                float targetPage = Mathf.Round(bookHelper.page);
                bookHelper.page = Mathf.Clamp(targetPage, bookHelper.MinPageVal(), bookHelper.MaxPageVal());

                float openRatio = GetOpenRatio();
                float fastMult  = CalculateBezier(openRatio, true);
                float slowMult  = CalculateBezier(openRatio, false);

                float currentWidth = colliderBaseX + openWidthOffset * fastMult;
                float currentLength = colliderBaseZ - openLengthOffset * slowMult;
                float currentCenterZ = colliderBaseZC - openCenterZOffset * slowMult;
                float pageNormalized = Mathf.InverseLerp(bookHelper.MinPageVal(), bookHelper.MaxPageVal(), bookHelper.page);
                float currentCenterX = (0.5f - pageNormalized) * colliderBaseX;

                if (bookHelper.page <= bookHelper.MinPageVal() + 0.1f)
                {
                    if (close != null) close.Play();
                    collider.size   = new Vector3(colliderBaseX, collider.size.y, colliderBaseZ);
                    collider.center = new Vector3(colliderBaseX * 0.5f, collider.center.y, colliderBaseZC);
                    isOpen = false;
                }
                else if (bookHelper.page >= bookHelper.MaxPageVal() - 0.1f)
                {
                    if (close != null) close.Play(); // FIX: libro cerrado por el final → sonido de cierre
                    collider.size   = new Vector3(colliderBaseX, collider.size.y, colliderBaseZ);
                    collider.center = new Vector3(-colliderBaseX * 0.5f, collider.center.y, colliderBaseZC);
                    isOpen = false;
                }
                else
                {
                    if (endFlip != null) endFlip.Play();
                    collider.size   = new Vector3(currentWidth, collider.size.y, currentLength);
                    collider.center = new Vector3(currentCenterX, collider.center.y, currentCenterZ);
                    isOpen = true;
                }
            }
            else
            {
                // Para el pasaporte (abrir/cerrar todo despacio al soltar):
                float openRatio = GetOpenRatio();
                if (openRatio < 0.3f)
                {
                    if (close != null) close.Play();
                    bookHelper.page = bookHelper.MinPageVal();
                    collider.size   = new Vector3(colliderBaseX, collider.size.y, colliderBaseZ);
                    collider.center = new Vector3(colliderBaseX * 0.5f, collider.center.y, colliderBaseZC);
                    isOpen = false;
                }
                else
                {
                    if (open != null) open.Play();
                    bookHelper.page = bookHelper.MaxPageVal();
                    collider.size   = new Vector3(colliderBaseX + openWidthOffset, collider.size.y, colliderBaseZ - openLengthOffset);
                    collider.center = new Vector3(-colliderBaseX * 0.5f, collider.center.y, colliderBaseZC - openCenterZOffset);
                    isOpen = true;
                }
            }

            SyncParentCollider();
        }

        private void LateUpdate()
        {
            // Forzar a que el colisionador de hojas se mantenga plano respecto a la raíz del libro (la mesa),
            // anulando la rotación de balanceo en Z que MegaBook aplica a su malla.
            if (rb != null)
            {
                transform.rotation = rb.transform.rotation;
            }
            else if (!Application.isPlaying)
            {
                var rootRb = transform.root.GetComponent<Rigidbody>();
                if (rootRb != null)
                {
                    transform.rotation = rootRb.transform.rotation;
                }
            }
        }

        public static float CalculateBezier(float t, bool fast)
        {
            Point p0 = new Point(0, 0);
            Point p1 = fast ? new Point(0.3f, 0.7f) : new Point(0.3f, 0.1f);
            Point p2 = fast ? new Point(0.7f, 0.9f) : new Point(0.7f, 0.3f);
            Point p3 = new Point(1, 1);

            float u   = 1 - t;
            float tt  = t * t;
            float uu  = u * u;
            float uuu = uu * u;
            float ttt = tt * t;

            Point p = uuu * p0;
            p += 3 * uu * t * p1;
            p += 3 * u * tt * p2;
            p += ttt * p3;

            return p.Y;
        }
    }
}