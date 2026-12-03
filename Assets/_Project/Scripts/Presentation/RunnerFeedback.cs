using Tumble.Simulation;
using UnityEngine;

namespace Tumble.Presentation
{
    // Listens to IMotorEvents for takeoff/landing dust puffs, slide/skid trails, and punchy
    // synthesized audio cues. Strictly read-only toward simulation (ADR-0001).
    public sealed class RunnerFeedback : MonoBehaviour, IMotorEvents
    {
        [SerializeField] bool enableAudio = true;
        [SerializeField] float audioVolume = 0.25f;

        PlayerMotor motor;
        Rigidbody body;
        ParticleSystem dustParticles;
        Material dustMaterial;
        Texture2D dustTexture;
        AudioSource audioSource;

        AudioClip jump1Clip;
        AudioClip jump2Clip;
        AudioClip jump3Clip;
        AudioClip rolloutClip;
        AudioClip diveClip;
        AudioClip landClip;

        float trailTimer;

        void Awake()
        {
            motor = GetComponentInParent<PlayerMotor>();
            body = GetComponentInParent<Rigidbody>();
            BuildDustSystem();
            BuildAudio();
        }

        void OnEnable()
        {
            if (motor != null)
                motor.AddListener(this);
        }

        void OnDisable()
        {
            if (motor != null)
                motor.RemoveListener(this);
        }

        void OnDestroy()
        {
            if (dustMaterial != null) Destroy(dustMaterial);
            if (dustTexture != null) Destroy(dustTexture);
            if (jump1Clip != null) Destroy(jump1Clip);
            if (jump2Clip != null) Destroy(jump2Clip);
            if (jump3Clip != null) Destroy(jump3Clip);
            if (rolloutClip != null) Destroy(rolloutClip);
            if (diveClip != null) Destroy(diveClip);
            if (landClip != null) Destroy(landClip);
        }

        void Update()
        {
            if (motor == null || body == null || dustParticles == null)
                return;

            trailTimer -= Time.deltaTime;
            if (trailTimer > 0f || !motor.Grounded)
                return;

            Vector3 flatVel = new Vector3(body.velocity.x, 0f, body.velocity.z);
            float speed = flatVel.magnitude;

            bool divingSlide = motor.State == MotorState.Diving && speed > 3f;
            bool sharpTurnSkid = motor.State == MotorState.Upright && speed > 3.5f
                && Vector3.Angle(flatVel, motor.transform.forward) > 95f;

            if (divingSlide || sharpTurnSkid)
            {
                EmitRing(motor.Position + Vector3.up * 0.08f, sharpTurnSkid ? 3 : 2, 1.4f, 0.26f);
                trailTimer = 0.055f;
            }
        }

        public void Jumped(PlayerId id)
        {
            if (motor == null)
                return;

            bool highJump = motor.SideFlip || motor.JumpStage >= 3;
            int count = motor.Rollout ? 10 : highJump ? 14 : motor.JumpStage == 2 ? 10 : 7;
            float speed = highJump ? 3.2f : 2.2f;
            EmitRing(motor.Position + Vector3.up * 0.08f, count, speed, 0.32f);

            if (!enableAudio || audioSource == null)
                return;

            AudioClip clip = motor.Rollout ? rolloutClip
                : motor.SideFlip || motor.JumpStage >= 3 ? jump3Clip
                : motor.JumpStage == 2 ? jump2Clip
                : jump1Clip;
            audioSource.PlayOneShot(clip, audioVolume);
        }

        public void Dived(PlayerId id)
        {
            if (motor == null)
                return;

            EmitRing(motor.Position + Vector3.up * 0.25f, 9, 2.8f, 0.3f);
            if (enableAudio && audioSource != null)
                audioSource.PlayOneShot(diveClip, audioVolume * 0.9f);
        }

        public void Landed(PlayerId id, float impactSpeed)
        {
            if (motor == null)
                return;

            float strength = Mathf.Clamp01(impactSpeed / 12f);
            int count = Mathf.RoundToInt(Mathf.Lerp(4f, 16f, strength));
            EmitRing(motor.Position + Vector3.up * 0.06f, count, Mathf.Lerp(1.6f, 4.0f, strength), 0.28f);

            if (enableAudio && audioSource != null && impactSpeed > 2f)
                audioSource.PlayOneShot(landClip, audioVolume * Mathf.Lerp(0.35f, 0.9f, strength));
        }

        public void GotUp(PlayerId id) { }
        public void Grabbed(PlayerId id) { }
        public void GrabBroke(PlayerId id) { }

        void EmitRing(Vector3 origin, int count, float radialSpeed, float size)
        {
            if (dustParticles == null)
                return;

            for (int i = 0; i < count; i++)
            {
                float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.25f, 0.25f);
                Vector3 dir = new Vector3(Mathf.Cos(angle), Random.Range(0.15f, 0.45f), Mathf.Sin(angle));
                var emit = new ParticleSystem.EmitParams
                {
                    position = origin + new Vector3(dir.x, 0f, dir.z) * 0.2f,
                    velocity = dir * radialSpeed,
                    startSize = size * Random.Range(0.75f, 1.25f),
                    startLifetime = Random.Range(0.22f, 0.36f),
                    startColor = new Color(0.96f, 0.95f, 0.92f, 0.72f),
                };
                dustParticles.Emit(emit, 1);
            }
        }

        void BuildDustSystem()
        {
            var go = new GameObject("RunnerDustParticles");
            go.transform.SetParent(motor != null ? motor.transform : transform, false);

            dustParticles = go.AddComponent<ParticleSystem>();
            var main = dustParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.15f;

            var emission = dustParticles.emission;
            emission.enabled = false;

            var sizeOverLifetime = dustParticles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.8f, 1f, 0.05f));

            var colorOverLifetime = dustParticles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = grad;

            dustTexture = BuildSoftPuffTexture(32);
            dustMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = dustTexture };

            var psRenderer = dustParticles.GetComponent<ParticleSystemRenderer>();
            psRenderer.sharedMaterial = dustMaterial;
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        }

        void BuildAudio()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;

            jump1Clip = CreateChirpClip("Jump1", 0.11f, 360f, 660f);
            jump2Clip = CreateChirpClip("Jump2", 0.13f, 460f, 840f);
            jump3Clip = CreateChirpClip("Jump3", 0.18f, 580f, 1180f);
            rolloutClip = CreateChirpClip("Rollout", 0.12f, 400f, 900f);
            diveClip = CreateWhooshClip("Dive", 0.16f);
            landClip = CreateThudClip("Land", 0.09f);
        }

        static Texture2D BuildSoftPuffTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                    float a = Mathf.SmoothStep(1f, 0f, r);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }

        static AudioClip CreateChirpClip(string clipName, float duration, float startHz, float endHz)
        {
            const int sampleRate = 22050;
            int count = Mathf.CeilToInt(duration * sampleRate);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(startHz, endHz, Mathf.Sqrt(t));
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = (1f - t) * Mathf.Clamp01(t * 20f);
                data[i] = Mathf.Sin(phase) * env;
            }
            var clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip CreateWhooshClip(string clipName, float duration)
        {
            const int sampleRate = 22050;
            int count = Mathf.CeilToInt(duration * sampleRate);
            var data = new float[count];
            float phase = 0f;
            float lp = 0f;
            var rng = new System.Random(42);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, noise, 0.25f);
                phase += (2f * Mathf.PI * Mathf.Lerp(260f, 140f, t)) / sampleRate;
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = (lp * 0.65f + Mathf.Sin(phase) * 0.35f) * env;
            }
            var clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip CreateThudClip(string clipName, float duration)
        {
            const int sampleRate = 22050;
            int count = Mathf.CeilToInt(duration * sampleRate);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = Mathf.Lerp(150f, 55f, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = (1f - t) * (1f - t);
                data[i] = Mathf.Sin(phase) * env;
            }
            var clip = AudioClip.Create(clipName, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
