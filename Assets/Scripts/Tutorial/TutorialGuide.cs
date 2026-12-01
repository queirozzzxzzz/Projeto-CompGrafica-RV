using UnityEngine;

public class TutorialGuide : MonoBehaviour
{
    [SerializeField] Transform player;
    [SerializeField] Transform arrow;          // seta 3D, filha do Player
    [SerializeField] float hideDistance = 1.5f;

    Transform target;

    void Start()
    {
        if (arrow != null) arrow.gameObject.SetActive(false);
    }

    public void SetTarget(Transform t)
    {
        target = t;
        if (arrow != null) arrow.gameObject.SetActive(true);
    }

    public void Clear()
    {
        target = null;
        if (arrow != null) arrow.gameObject.SetActive(false);
    }

    void Update()
    {
        if (target == null || arrow == null || player == null) return;

        Vector3 dir = target.position - player.position;
        dir.y = 0f;

        arrow.gameObject.SetActive(dir.magnitude > hideDistance);
        if (dir.sqrMagnitude > 0.01f)
            arrow.rotation = Quaternion.LookRotation(dir);
    }
}