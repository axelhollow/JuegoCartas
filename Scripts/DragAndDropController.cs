using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class DragAndDropController : MonoBehaviour
{
    private Camera cam;
    private GameObject selectedObject;
    private static DragAndDropController owner;
    private static readonly Plane DragPlane = new Plane(Vector3.up, Vector3.up * 0.2f);
    private Vector3 grabOffset, origin;
    private Transform originParent;
    private int originIndex;
    private bool moved;
    private float lastClick = float.NegativeInfinity;
    public float stackOffset = 0.2f;
    public bool agarrada = false;
    public int valorCarta;
    private TextMeshProUGUI monedas;
    private bool pushing;
    private Vector3 pushTarget;

    public void PushAside(Vector3 source, float distance, float duration)
    {
        if (agarrada) return;
        // A rapid purchase adds to the previous destination, even on the same frame.
        var start = pushing ? pushTarget : transform.position;
        var direction = start - source;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector3.right;
        StopPush();
        pushTarget = start + direction.normalized * distance;
        pushing = true;
        LeanTween.move(gameObject, pushTarget, duration).setIgnoreTimeScale(true)
            .setOnComplete(() => pushing = false);
    }

    private void StopPush()
    {
        if (!pushing) return;
        LeanTween.cancel(gameObject, false, TweenAction.MOVE);
        pushing = false;
    }

    void Start()
    {
        cam = Camera.main;
        var day = DayCycleManager.Instance;
        monedas = day ? day.monedasActuales : GameObject.Find("NumMonedas")?.GetComponent<TextMeshProUGUI>();
    }

    private void Update()
    {
        if (!owner && Input.GetMouseButtonDown(0) && !GameManager.PointerBlocked)
            TryGrab(cam.ScreenPointToRay(Input.mousePosition));

        if (!agarrada) return;
        bool released = Input.GetMouseButtonUp(0);
        if (GameManager.BoardBlocked || (!released && !Input.GetMouseButton(0)) ||
            (released && GameManager.PointerBlocked))
        {
            CancelDrag();
            return;
        }
        // Sample the pointer on mouse-up too, even if the last frame was skipped.
        MoveTo(cam.ScreenPointToRay(Input.mousePosition));
        if (released) Drop();
    }

    private void TryGrab(Ray ray)
    {
        if (owner || GameManager.PointerBlocked || !DragPlane.Raycast(ray, out float distance)) return;
        if (!Physics.Raycast(ray, out var hit) || hit.collider.gameObject != gameObject) return;
        if (!CompareTag("Draggable") && !CompareTag("Sobre")) return;
        StopPush();
        BoardEffects.FinishReveal(transform);
        selectedObject = gameObject;
        owner = this;
        origin = transform.position;
        originParent = transform.parent;
        originIndex = transform.GetSiblingIndex();
        grabOffset = origin - ray.GetPoint(distance);
        grabOffset.y = 0f;
        moved = false;
        agarrada = true;
        AudioManager.TryPlaySFX("Coger");
    }

    private void MoveTo(Ray ray)
    {
        if (!agarrada || !DragPlane.Raycast(ray, out float distance)) return;
        var point = ray.GetPoint(distance) + grabOffset;
        if (!moved)
        {
            var displacement = point - origin;
            displacement.y = 0f;
            if (displacement.sqrMagnitude < 0.0025f) return;
            moved = true;
            lastClick = float.NegativeInfinity;
            transform.SetParent(null, true);
            BoardEffects.ShowHints(transform);
        }
        transform.position = point;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) CancelDrag();
    }

    private void OnDisable()
    {
        StopPush();
        if (owner == this) { BoardEffects.ClearHints(); owner = null; }
        agarrada = false;
        selectedObject = null;
        lastClick = float.NegativeInfinity;
    }

    public static void CancelCurrent()
    {
        if (owner) owner.CancelDrag();
    }

    private void CancelDrag()
    {
        if (!agarrada) return;
        if (moved)
        {
            transform.SetParent(originParent, true);
            transform.SetSiblingIndex(originIndex);
            transform.position = origin;
        }
        lastClick = float.NegativeInfinity;
        Release();
    }

    private void Release()
    {
        BoardEffects.ClearHints();
        owner = null;
        agarrada = false;
        selectedObject = null;
        originParent = null;
        Physics.SyncTransforms();
    }

    private void Drop()
    {
        if (!agarrada) return;
        if (!moved)
        {
            Release();
            if (CompareTag("Sobre"))
            {
                float interval = Time.unscaledTime - lastClick;
                lastClick = Time.unscaledTime;
                if (TryGetComponent(out SobreDeCartas pack) && interval < pack.tiempoEntreClicks)
                    pack.Open();
                else if (TryGetComponent(out SobreInicioOff starter) && interval < starter.tiempoEntreClicks)
                    starter.Open();
            }
            return;
        }
        Physics.SyncTransforms();
        Vector3 point = transform.position;
        TryStack(selectedObject);
        point.y = -0.8450004f;
        transform.position = point;
        Release();
        AudioManager.TryPlaySFX("Dejar");
    }

    void TryStack(GameObject droppedObject)
    {
        // Start above the queue so even a high stack cannot hide its root.
        var candidates = Physics.RaycastAll(droppedObject.transform.position + Vector3.up * 10f, Vector3.down, 20f)
            .Where(h => !h.collider.transform.IsChildOf(droppedObject.transform) &&
                (h.collider.CompareTag("Draggable") || h.collider.CompareTag("Mercado")))
            .OrderBy(h => h.distance).ToArray();
        if (candidates.Length > 0)
        {
            RaycastHit hit = candidates[0];
            if (hit.collider.CompareTag("Draggable"))
            {
                Transform target = CardStackQueue.Root(hit.collider.transform);
                if (target == droppedObject.transform || target.IsChildOf(droppedObject.transform)) return;
                droppedObject.transform.SetParent(target, true);
                CardStackQueue.Flatten(target);
            }

            //Metodo correcto
            if (hit.collider.CompareTag("Mercado"))
            {

                List<Transform> allObjectsToSell = GetAllDescendantsBreadthFirst(droppedObject.transform);
                allObjectsToSell.Add(droppedObject.transform); // Añade el objeto padre al final

                int amount = 0, sales = 0;
                foreach (Transform obj in allObjectsToSell)
                {
                    DragAndDropController dac = obj.GetComponent<DragAndDropController>();
                    if (dac != null && dac.valorCarta > -1)
                    {
                        amount += dac.valorCarta;
                        if (dac.CompareTag("Draggable")) sales += dac.valorCarta;
                    }
                    Destroy(obj.gameObject);
                }
                monedas.text = (int.Parse(monedas.text) + amount).ToString();
                if (PackProgress.Instance) PackProgress.Instance.Credit(sales);
                BoardEffects.Sale(droppedObject,hit.collider.transform,amount);
                ComprarSobre.PulseMoney(monedas);
                //sonido
                AudioManager.TryPlaySFX("Dinero");
            }

        }
    }

    List<Transform> GetAllDescendantsBreadthFirst(Transform root)
    {
        Queue<Transform> queue = new Queue<Transform>();
        List<Transform> result = new List<Transform>();

        foreach (Transform child in root)
        {
            queue.Enqueue(child);
        }

        while (queue.Count > 0)
        {
            Transform current = queue.Dequeue();
            result.Add(current);

            foreach (Transform child in current)
            {
                queue.Enqueue(child);
            }
        }

        return result;
    }
}
