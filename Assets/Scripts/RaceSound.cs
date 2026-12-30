using UnityEngine;
using System.Collections.Generic;

public static class RaceSound
{
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static readonly AudioSource[] channels = new AudioSource[3];
    static AudioSource music;
    public static float Sfx { get; private set; }
    public static float Music { get; private set; }

    public static void Open(GameObject host)
    {
        AudioListener.pause = false;
        for (int i=0;i<channels.Length;i++)
        {
            var channel = host.AddComponent<AudioSource>();
            channel.spatialBlend = 0;
            channel.panStereo = i == 0 ? 0 : i == 1 ? -0.24f : 0.24f;
            channel.ignoreListenerPause = i == 0;
            channels[i] = channel;
        }
        clips.Clear();
        foreach (var clip in Resources.LoadAll<AudioClip>("Sound")) clips[clip.name] = clip;
        music = host.AddComponent<AudioSource>();
        music.spatialBlend = 0;
        music.loop = true;
        music.ignoreListenerPause = true;
        Music = PlayerPrefs.GetFloat("ncr.music",0.36f);
        Sfx = PlayerPrefs.GetFloat("ncr.sfx",0.78f);
        music.volume = Music;
        if (clips.TryGetValue("Pulse",out var bed)) { music.clip = bed; music.Play(); }
    }

    public static void SetPaused(bool pause)
    {
        AudioListener.pause = pause;
        music.volume = Music * (pause ? 0.35f : 1);
    }

    public static void Adjust(bool bed, float amount)
    {
        if (bed) music.volume = Music = Mathf.Clamp01(Music + amount);
        else Sfx = Mathf.Clamp01(Sfx + amount);
        PlayerPrefs.SetFloat(bed ? "ncr.music" : "ncr.sfx", bed ? Music : Sfx);
        Play("Click");
    }

    public static void Play(string cue, float gain = 0.6f, int channel = 0, AudioClip clip = null)
    {
        if (!clip && !clips.TryGetValue(cue, out clip)) return;
        channels[channel].PlayOneShot(clip, gain * Sfx);
    }
}
