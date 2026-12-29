using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
public sealed class MeadowBackdrop : MonoBehaviour
{
    public Camera boardCamera;

    private void LateUpdate()
    {
        if (boardCamera == null) return;
        var focus = boardCamera.transform.position;
        float height = 2 * boardCamera.orthographicSize;
        transform.position = new Vector3(focus.x, transform.position.y, focus.z);
        transform.localScale = new Vector3(height * boardCamera.aspect, 0.02f, height);
    }
}
