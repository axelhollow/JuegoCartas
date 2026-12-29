using System.Collections.Generic;
using UnityEngine;

// Card transforms form a flat FIFO queue; decorative children are never inputs.
public static class CardStackQueue
{
    public static void Flatten(Transform root)
    {
        var cards = new List<Transform>();
        Collect(root, cards);
        foreach (Transform card in cards)
            if (card.parent != root) card.SetParent(root, true);
        // Preserve arrival order when a whole stack is dropped onto another stack.
        foreach (Transform card in cards) card.SetAsLastSibling();
    }

    private static void Collect(Transform root, List<Transform> cards)
    {
        foreach (Transform child in root)
        {
            if (child.GetComponent<CartasJson>() == null) continue;
            cards.Add(child);
            Collect(child, cards);
        }
    }

    public static bool IsAvailable(GameObject card, Transform owner)
    {
        // A press alone leaves the input in place. MoveTo detaches it on actual drag.
        return card && card.activeInHierarchy && card.transform.parent == owner;
    }

    public static Transform Root(Transform card)
    {
        while (card.parent != null && card.parent.GetComponent<CartasJson>() != null)
            card = card.parent;
        return card;
    }

    public static GameObject Produce(GameObject prefab, Transform owner)
    {
        Vector3 position = owner.position + Vector3.right * 2f;
        // Stack outputs beside the station, leaving its input queue untouched.
        Transform target = null;
        foreach (RaycastHit hit in Physics.RaycastAll(position + Vector3.up * 5f, Vector3.down, 10f))
        {
            var card = hit.collider.GetComponent<CartasJson>();
            if (card == null) continue;
            Transform root = Root(card.transform);
            if (root == owner || root.IsChildOf(owner)) continue;
            if (target == null || hit.collider.transform.position.y > target.position.y) target = root;
        }
        GameObject output = Object.Instantiate(prefab, position, prefab.transform.rotation);
        if (target != null) output.transform.SetParent(target, true);
        BoardEffects.Complete(output,owner);
        return output;
    }
}
