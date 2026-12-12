using UnityEngine;

public class StormBladeBullet : MonoBehaviour
{
    private PlayerManager caster;
    private (float physical, float magical, float fire, float holy, float lightning) damage;

    [Header("Instantiated FX")]
    private GameObject instantiatedImpactParticle;
    public GameObject impactParticlePrefab;

    private bool hasCollided = false;
    private Rigidbody stormBladeBulletRigidbody;

    void Awake()
    {
        stormBladeBulletRigidbody = GetComponent<Rigidbody>();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!hasCollided)
        {
            hasCollided = true;
            InstantiateImpactParticleFX();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasCollided || caster == null)
            return;

        var target = other.GetComponentInParent<CharacterManager>();
        if (target == null || target == caster || target.isDead.Value ||
            target.characterNetworkManager.isInvulnerable.Value)
            return;

        if (!WorldUtilityManager.instance.CanIDamageThisTarget(
                caster.characterGroup, target.characterGroup))
            return;

        hasCollided = true;

        if (caster.IsOwner && caster.IsSpawned && target.IsSpawned)
        {
            Vector3 hitPoint = other.ClosestPoint(transform.position);
            float angle = Vector3.SignedAngle(
                caster.transform.forward, target.transform.forward, Vector3.up);

            target.characterNetworkManager.NotifyTheServerOfCharacterDamageServerRpc(
                target.NetworkObjectId, caster.NetworkObjectId,
                damage.physical, damage.magical, damage.fire, damage.holy, damage.lightning,
                angle, 0f, hitPoint.x, hitPoint.y, hitPoint.z);
        }

        InstantiateImpactParticleFX();
    }

    private void InstantiateImpactParticleFX()
    {
        if (impactParticlePrefab != null)
        {
            instantiatedImpactParticle = Instantiate(impactParticlePrefab, transform.position, Quaternion.identity);
            Destroy(instantiatedImpactParticle, 3f);
        }

        Destroy(gameObject);
    }

    public void InitializeStormBladeBullet(PlayerManager player,
        (float physical, float magical, float fire, float holy, float lightning) damage)
    {
        caster = player;
        this.damage = damage;
    }
}
