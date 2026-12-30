using UnityEngine;
using System.Collections.Generic;

// The renderer, wheels and engine come from each existing car in the scene.
// Reuse one world-space emitter per car for all short-lived particles.
public sealed class CarEffects
{
    readonly RaceCarController car;
    readonly AudioSource engine;
    readonly ParticleSystem particles;
    readonly List<Transform> wheels = new List<Transform>();
    readonly Color accent;
    readonly Transform root;
    float nextSmoke;

    public CarEffects(RaceCarController driver)
    {
        car = driver;
        root = car.transform;
        accent = car.player == 1 ? new Color(0.08f,0.84f,1) : new Color(1,0.12f,0.35f);
        engine = car.GetComponent<AudioSource>();
        engine.playOnAwake = false;
        engine.spatialBlend = 0;
        engine.panStereo = car.player == 1 ? -0.22f : 0.22f;
        engine.loop = true;
        engine.volume = 0;
        engine.Play();
        bool backwards = false;
        foreach (var t in root.GetComponentsInChildren<Transform>())
        {
            if (!t.name.StartsWith("wheel-")) continue;
            wheels.Add(t);
            if (t.name.StartsWith("wheel-front") && root.InverseTransformPoint(t.position).z < -0.1f)
                backwards = true;
        }
        if (backwards)
            foreach (Transform child in root) child.RotateAround(root.position, Vector3.up, 180);
        Material paint = Resources.Load<Material>(car.player == 1 ? "Thunder" : "Phantom");
        if (paint)
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterial = paint;

        particles = car.gameObject.AddComponent<ParticleSystem>();
        particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.playOnAwake = false;
        main.loop = true;
        main.maxParticles = 250;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        var emission = particles.emission;
        emission.enabled = false;
        var shape = particles.shape;
        shape.enabled = false;
        var size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
        var billboard = particles.GetComponent<ParticleSystemRenderer>();
        if (billboard) billboard.sharedMaterial = Resources.Load<Material>("Plasma");
        particles.Play();
    }

    public void Sound(bool racing, float speed, bool nitro)
    {
        engine.volume = racing ? (0.12f + Mathf.Clamp01(speed/100) * 0.22f) * RaceSound.Sfx : 0;
        engine.pitch = 0.75f + Mathf.Clamp01(speed/105) * 0.93f + (nitro ? 0.15f : 0);
        if (racing)
            foreach (var wheel in wheels)
                wheel.Rotate(root.right, (car.WrongWay ? -1 : 1) * speed * 53.05f * Time.deltaTime, Space.World);
    }

    public void Trails(bool boost, bool smoke, bool shield)
    {
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector3 exhaust = root.TransformPoint(sign*0.38f,0.25f,-1.25f);
            if (boost)
            {
                Emit(exhaust, -root.forward*3 + Random.insideUnitSphere, accent, 0.32f, 0.17f);
                Emit(exhaust, -root.forward*2, Color.white, 0.17f, 0.08f);
            }
            if (smoke && Time.time >= nextSmoke)
                Emit(exhaust, Vector3.up*1.6f - root.forward, new Color(0.68f,0.73f,0.88f,0.47f),0.62f,0.55f);
            if (shield)
            {
                float a = Time.time * 5;
                Emit(root.position + new Vector3(Mathf.Sin(a)*sign,0.43f,Mathf.Cos(a)*sign*1.38f),
                     Vector3.up, new Color(0.84f,0.42f,1), 0.13f,0.15f);
            }
        }
        if (smoke && Time.time >= nextSmoke) nextSmoke = Time.time + 0.04f;
    }

    public void Burst(Color color, int count)
    {
        for (int i=0; i<count; i++)
            Emit(car.GetComponent<Rigidbody>().position + Vector3.up*0.4f, Random.insideUnitSphere*3 + Vector3.up*2,
                 color, Random.Range(0.08f,0.22f), Random.Range(0.2f,0.55f));
    }

    void Emit(Vector3 point, Vector3 velocity, Color color, float size, float duration)
    {
        var p = new ParticleSystem.EmitParams
        {
            position = point, velocity = velocity, startColor = color, startSize = size, startLifetime = duration
        };
        particles.Emit(p,1);
    }
}
