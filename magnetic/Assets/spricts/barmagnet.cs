using UnityEngine;

public class barmagnet : MonoBehaviour
{
    private CapsuleCollider cc;
    public float power = 7.5f;

    [Header("磁力の安全設定")]
    [Tooltip("距離0付近で磁力が無限大になることを防ぐ最小距離です。")]
    [SerializeField, Min(0.01f)] private float minimumForceDistance = 0.2f;
    [Tooltip("1フレームに加える磁力の最大値です。")]
    [SerializeField, Min(0.01f)] private float maximumForce = 100f;

    // Start is called before the first frame update
    void Start()
    {
        cc = gameObject.GetComponent<CapsuleCollider>();
        cc.isTrigger = true;
        cc.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (this.gameObject.GetComponent<electromagnet>() == null)
        {
            if(PlayerControler.Playing == true)
            {
                cc.enabled = true;
            }
            else
            {
                cc.enabled = false;
            }
        }
    }
    private void OnTriggerStay(Collider other)
    {
        if (other.attachedRigidbody != null && other.CompareTag("Fe"))
        {
            Vector3 forceDirection = transform.position - other.transform.position;
            float distance = Mathf.Max(forceDirection.magnitude, minimumForceDistance);
            forceDirection.Normalize();

            // 近距離で物理演算が暴走しないよう、逆二乗の磁力に上限を設けます。
            float forceMagnitude = Mathf.Min(power / (distance * distance), maximumForce);
            other.attachedRigidbody.AddForce(forceDirection * forceMagnitude);
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        minimumForceDistance = Mathf.Max(0.01f, minimumForceDistance);
        maximumForce = Mathf.Max(0.01f, maximumForce);
    }
#endif
}
