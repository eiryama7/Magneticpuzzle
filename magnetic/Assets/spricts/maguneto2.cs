using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class maguneto2 : MonoBehaviour
{
    [SerializeField] private Transform pint1;
    [SerializeField] private Transform pint2;

    private Rigidbody rb;
    public Vector3 localForceDirection = Vector3.forward;

    [SerializeField] public float power = 47.75f;
    Vector3 originalPosition;
    Vector3 originalRotation;
    bool hasreset = false;
    bool hasrecodeposition = false;
    public bool overlapping = false;

    private BoxCollider kabeCollider;
    BoxCollider thisCollider;

    public GameObject Player;
    PlayerControler PlayerControler;
    [SerializeField] public bool CanDestroy = false;

    // 複数のコライダーと重なった場合でも、1つ抜けただけで解除されないよう記録します。
    private readonly HashSet<Collider> overlappingColliders = new HashSet<Collider>();
    // Start is called before the first frame update
    void Start()
    {
        thisCollider = gameObject.GetComponent<BoxCollider>();
        Player = GameObject.Find("MainCamera");
        originalPosition = transform.position;
        originalRotation = transform.eulerAngles;
        rb = gameObject.GetComponent<Rigidbody>();
        rb.useGravity = false;
        //このオブジェクトの体積を計算して、その値をPlayerControlerのweightsに加算する 
        if (CanDestroy == true)
        {
            PlayerControler.weights += MagnetWeightCalculator.Calculate(transform.localScale, power);
        }
        rb.freezeRotation = true;
        
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if(PlayerControler.Playing == true)
        {
            if(hasrecodeposition == false)
            {
                originalPosition = transform.position;
                originalRotation = transform.eulerAngles;
                hasrecodeposition = true;
            }
            rb.useGravity = true;
            hasreset = false;
            rb.freezeRotation = false;
            Vector3 Vpoint1 = pint1.position;
            Vector3 Vpoint2 = pint2.position;
            Vector3 worldForceDirection = transform.TransformDirection(localForceDirection);
            float anglu = this.transform.localEulerAngles.x;
            if(anglu > 180 )
            {
                anglu = anglu - 360;
            }
            if(anglu <= 30f && anglu >= -30f)
            {
                Vector3 force1;
                Vector3 force2;
                if (pint1.transform.position.z > 0 )//壁はワールド座標Xを1.5にして磁石の反応範囲は0から1.5の間にする
                { 
                    force1 = worldForceDirection * power * pint1.transform.position.z;
                    rb.AddForceAtPosition(force1, Vpoint1, ForceMode.Force);
                }
                if (pint2.transform.position.z > 0)
                {
                    force2 = worldForceDirection * power * pint2.transform.position.z;
                    rb.AddForceAtPosition(force2, Vpoint2, ForceMode.Force);
                }
            }
        }
        else
        {
            rb.useGravity = false;
            rb.linearVelocity = Vector3.zero;
            if(hasreset == false)
            {
                transform.position = originalPosition;
                rb.linearVelocity = Vector3.zero;
                transform.eulerAngles = new Vector3(0, 0, originalRotation.z);
                rb.linearVelocity = Vector3.zero;
                rb.freezeRotation = true;
                hasreset = true;
                hasrecodeposition = false;
                overlappingColliders.Clear();
                overlapping = false;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        RegisterOverlap(other);
    }

    private void OnTriggerStay(Collider other)
    {
        RegisterOverlap(other);
    }

    private void OnTriggerExit(Collider other)
    {
        RemoveDestroyedOverlaps();
        overlappingColliders.Remove(other);
        overlapping = overlappingColliders.Count > 0;
    }

    private void RegisterOverlap(Collider other)
    {
        RemoveDestroyedOverlaps();
        if (other == null || other.transform.IsChildOf(transform))
        {
            return;
        }

        // タグのないステージ固定物も含め、磁石自身以外のColliderは重なりとして扱います。
        // ホワイトボード本体は磁石より奥にあり、通常はこの接触範囲へ入りません。
        if (!IsBlockingPlacementCollider(other, transform))
        {
            return;
        }

        overlappingColliders.Add(other);
        overlapping = true;
    }

    /// <summary>移動直後の現在位置で、磁石や禁止領域との重なりを即時再計算します。</summary>
    public bool RefreshOverlapState()
    {
        RemoveDestroyedOverlaps();
        if (thisCollider == null)
        {
            thisCollider = GetComponent<BoxCollider>();
        }
        if (thisCollider == null)
        {
            overlapping = false;
            return false;
        }

        overlappingColliders.Clear();
        Vector3 scale = transform.lossyScale;
        Vector3 absoluteScale = new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
        Vector3 halfExtents = Vector3.Scale(thisCollider.size * 0.5f, absoluteScale);
        Vector3 center = transform.TransformPoint(thisCollider.center);
        Collider[] colliders = Physics.OverlapBox(
            center, halfExtents, transform.rotation, ~0, QueryTriggerInteraction.Collide);
        for (int index = 0; index < colliders.Length; index++)
        {
            Collider other = colliders[index];
            if (other == null || other.transform.IsChildOf(transform))
            {
                continue;
            }

            if (IsBlockingPlacementCollider(other, transform))
            {
                overlappingColliders.Add(other);
            }
        }

        overlapping = overlappingColliders.Count > 0;
        return overlapping;
    }

    /// <summary>
    /// 配置する磁石自身を除き、ステージ上の有効なColliderを設置不可の対象にします。
    /// 初回配置と配置済み磁石の移動で同じ基準を使うためpublicにしています。
    /// </summary>
    public static bool IsBlockingPlacementCollider(Collider other, Transform movingMagnet)
    {
        if (other == null || movingMagnet == null || !other.enabled || !other.gameObject.activeInHierarchy)
        {
            return false;
        }

        return !other.transform.IsChildOf(movingMagnet);
    }

    /// <summary>破棄済みColliderが残って永久に重なり判定になる問題を防ぎます。</summary>
    private void RemoveDestroyedOverlaps()
    {
        overlappingColliders.RemoveWhere(collider => collider == null);
        overlapping = overlappingColliders.Count > 0;
    }
}
