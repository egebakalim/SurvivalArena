using TMPro;
using UnityEngine;

public sealed class CombatEffects : MonoBehaviour
{
    private const int MaxNumbers = 64;
    private const int WarmNumbers = 32;
    private const float Lifetime = .6f;
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Material particleMaterial;
    private readonly TextMeshPro[] numbers = new TextMeshPro[MaxNumbers];
    private readonly float[] ages = new float[MaxNumbers];
    private int created;
    private ParticleSystem sparks;

    private void Awake()
    {
        for (int i = 0; i < WarmNumbers; i++) CreateNumber();
        var obj = new GameObject("Combat sparks");
        obj.transform.SetParent(transform, false);
        sparks = obj.AddComponent<ParticleSystem>();
        sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = sparks.main;
        main.playOnAwake = false;
        main.loop = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 192;
        var emission = sparks.emission;
        emission.enabled = false;
        var shape = sparks.shape;
        shape.enabled = false;
        var size = sparks.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0,1,1,0));
        var renderer = sparks.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = particleMaterial;
        renderer.sortingOrder = 8;
        sparks.Play();
    }

    private void CreateNumber()
    {
        var obj = new GameObject("Damage number", typeof(RectTransform));
        obj.SetActive(false);
        obj.transform.SetParent(transform, false);
        var text = obj.AddComponent<TextMeshPro>();
        text.font = font;
        text.fontSize = 4;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(2, .7f);
        text.renderer.sortingOrder = 10;
        numbers[created++] = text;
    }

    public void Number(Vector2 position, int damage)
    {
        int slot = 0;
        while (slot < created && numbers[slot].gameObject.activeSelf) slot++;
        if (slot == MaxNumbers) return;
        if (slot == created) CreateNumber();
        var number = numbers[slot];
        ages[slot] = 0;
        number.transform.position = position + new Vector2((slot % 3 - 1) * .12f, .46f);
        number.color = new Color32(255, 229, 170, 255);
        number.SetText("{0}", damage);
        number.gameObject.SetActive(true);
    }

    public void Burst(Vector2 position, Color32 color, int count, float speed)
    {
        for (int i = 0; i < count; i++)
        {
            // Deterministic fan: cosmetic randomness must not consume the wave/upgrade RNG.
            float angle = (i * 2.39996f + position.x) % (2 * Mathf.PI);
            var particle = new ParticleSystem.EmitParams {
                position = position, velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (speed * (.6f + .2f * (i % 3))),
                startColor = color, startLifetime = .18f + .04f * (i % 4), startSize = .065f + .025f * (i % 3),
                rotation = angle * Mathf.Rad2Deg
            };
            sparks.Emit(particle, 1);
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0) return;
        for (int i = 0; i < created; i++)
        {
            var n = numbers[i];
            if (!n.gameObject.activeSelf) continue;
            ages[i] += dt;
            if (ages[i] >= Lifetime) { n.gameObject.SetActive(false); continue; }
            n.transform.position += Vector3.up * (1.05f * dt);
            n.alpha = Mathf.Clamp01((Lifetime - ages[i]) / .26f);
        }
    }

    public void Clear()
    {
        for (int i = 0; i < created; i++) numbers[i].gameObject.SetActive(false);
        sparks.Clear();
    }
}
