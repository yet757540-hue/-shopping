using UnityEngine;

public class EffectAttach : MonoBehaviour
{
    [SerializeField]
    [Tooltip("再生するエフェクト")]
    private ParticleSystem[] particles;

    private void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Player"))
            return;

        foreach (ParticleSystem particle in particles)
        {
            if (particle == null)
                continue;

            ParticleSystem newParticle = Instantiate(particle, transform.position, Quaternion.identity);
            newParticle.Play();
        }
    }
}